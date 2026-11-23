using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 게임 코드의 진입점. 설치된 카테고리마다 프로필에 따라 서비스를 만들고, 단계 순서대로 초기화한다.
    /// </summary>
    public static class PlatformServices
    {
        private static readonly Dictionary<Type, IPlatformService> s_services = new Dictionary<Type, IPlatformService>();
        private static readonly List<(ICategoryModule module, IPlatformService service)> s_built =
            new List<(ICategoryModule, IPlatformService)>();

        private static readonly PlayerContext s_player = new PlayerContext();
        private static bool s_isBuilt;

        /// <summary>현재 사용자 ID. 계정 패키지가 없으면 게임 코드가 SetPlayerId로 채운다.</summary>
        public static PlayerContext Player => s_player;

        /// <summary>서비스를 만들 때 쓴 프로필. 만들기 전이면 null.</summary>
        public static PlatformServicesProfile ActiveProfile { get; private set; }

        /// <summary>
        /// 카테고리 서비스를 꺼낸다. 아직 만들지 않았으면 Resources의 설정으로 만든다.
        /// 쓸 제공사가 없으면 IsSupported == false인 서비스를 돌려준다 (null을 돌려주지 않는다).
        /// </summary>
        public static T Get<T>() where T : class, IPlatformService
        {
            EnsureBuilt();
            if (s_services.TryGetValue(typeof(T), out var service)) return (T)service;

            throw new InvalidOperationException(
                $"No category module provides {typeof(T).Name}. Check that the category package is installed.");
        }

        /// <summary>
        /// 타입으로 서비스를 찾는다. 디버그 화면처럼 카테고리 타입을 컴파일 시점에 모르는 곳에서 쓴다.
        /// 카테고리 패키지가 설치되지 않았으면 false.
        /// </summary>
        public static bool TryGet(Type serviceType, out IPlatformService service)
        {
            EnsureBuilt();
            return s_services.TryGetValue(serviceType, out service);
        }

        /// <summary>
        /// 프로필로 서비스를 만든다. 이미 만들었으면 버리고 다시 만든다.
        /// profile이 null이면 Resources의 PlatformServicesConfig에서 현재 빌드 대상의 프로필을 읽는다.
        /// </summary>
        public static void Build(PlatformServicesProfile profile = null)
        {
            // 버리는 서비스가 공통 이벤트 통로나 사용자 변경 알림에 걸어 둔 구독을 푼다.
            foreach (var (_, old) in s_built)
            {
                if (!(old is IDisposable disposable)) continue;
                try
                {
                    disposable.Dispose();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            s_services.Clear();
            s_built.Clear();

            ActiveProfile = profile != null ? profile : PlatformServicesConfig.LoadActiveProfile();
            if (ActiveProfile == null)
            {
                LogWarning("No PlatformServicesProfile for this build target. Every category is unsupported.");
            }

            foreach (var module in CategoryRegistry.Modules)
            {
                var service = BuildCategory(module, ActiveProfile);
                s_services[module.ServiceType] = service;
                s_built.Add((module, service));
            }

            s_isBuilt = true;
        }

        /// <summary>
        /// 단계(InitPhase) 순서대로 초기화한다. 같은 단계의 카테고리는 병렬로 진행한다.
        /// 지원되지 않는 카테고리는 건너뛴다. 하나라도 실패하면 실패 결과에 실패한 카테고리를 모두 적는다.
        /// </summary>
        public static async Awaitable<Result> InitializeAsync(PlatformServicesProfile profile = null)
        {
            if (profile != null || !s_isBuilt) Build(profile);

            var order = new List<(ICategoryModule module, IPlatformService service)>(s_built);
            order.Sort((a, b) => a.module.Phase.CompareTo(b.module.Phase));

            var failures = new List<(string category, ServiceError error)>();
            var index = 0;
            while (index < order.Count)
            {
                var phase = order[index].module.Phase;
                var running = new List<(string category, Awaitable<Result> task)>();

                for (; index < order.Count && order[index].module.Phase == phase; index++)
                {
                    var (module, service) = order[index];
                    if (!service.IsSupported) continue;
                    running.Add((module.CategoryId, service.InitializeAsync()));
                }

                foreach (var (category, task) in running)
                {
                    Result result;
                    try
                    {
                        result = await task;
                    }
                    catch (Exception e)
                    {
                        // 제공사 예외 하나 때문에 나머지 카테고리 초기화가 멈추지 않게 한다.
                        Debug.LogException(e);
                        result = Result.Fail(ErrorKind.Sdk, $"Unhandled exception: {e.Message}");
                    }

                    if (!result.IsSuccess) failures.Add((category, result.Error));
                }
            }

            if (failures.Count == 0) return Result.Success;

            var message = new StringBuilder("Initialization failed: ");
            for (var i = 0; i < failures.Count; i++)
            {
                if (i > 0) message.Append(", ");
                message.Append(failures[i].category).Append(" (").Append(failures[i].error).Append(')');
            }

            return Result.Fail(failures[0].error.Kind, message.ToString());
        }

        private static IPlatformService BuildCategory(ICategoryModule module, PlatformServicesProfile profile)
        {
            var categoryId = module.CategoryId;
            var entries = profile == null ? null : profile.GetProviders(categoryId);

            var requested = new List<string>();
            if (entries != null)
            {
                foreach (var entry in entries) requested.Add(entry?.ProviderId);
            }

            var selection = ProviderSelection.Resolve(
                categoryId, requested, id => ProviderRegistry.IsRegistered(categoryId, id), module.Mode);

            foreach (var warning in selection.Warnings) LogWarning(warning);

            if (selection.Selected.Count == 0) return module.CreateUnsupported();

            var providers = new List<IProvider>(selection.Selected.Count);
            foreach (var providerId in selection.Selected)
            {
                var context = new ProviderContext(categoryId, providerId, FindSettings(entries, providerId), s_player);
                providers.Add(ProviderRegistry.Create(context));
            }

            return module.CreateService(providers);
        }

        private static ProviderSettings FindSettings(IReadOnlyList<ProviderEntry> entries, string providerId)
        {
            if (entries == null) return null;
            foreach (var entry in entries)
            {
                if (entry != null && entry.ProviderId == providerId) return entry.Settings;
            }

            return null;
        }

        private static void EnsureBuilt()
        {
            if (!s_isBuilt) Build();
        }

        private static void LogWarning(string message)
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices] {message}");
        }

        // 도메인 리로드를 끈 에디터에서 이전 플레이 세션의 서비스가 남지 않게 한다.
        // 제공사와 카테고리 등록은 다시 등록될 때 덮어쓰므로 지우지 않는다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ResetForTests();

        internal static void ResetForTests()
        {
            s_services.Clear();
            s_built.Clear();
            s_isBuilt = false;
            ActiveProfile = null;
            s_player.Reset();
        }
    }
}
