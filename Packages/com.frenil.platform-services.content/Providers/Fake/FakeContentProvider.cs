using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using Object = UnityEngine.Object;
#if PS_SDK_ADDRESSABLES
using Frenil.PlatformServices.Content.AddressablesProvider;
#endif

namespace Frenil.PlatformServices.Content.Fake
{
    public enum FakeContentMode
    {
        /// <summary>흉내 내지 않는다. Addressables가 있으면 실제로 확인하고 받고 로드한다. 없으면 받을 것이 없는 최신 상태.</summary>
        PassThrough,

        /// <summary>받을 것이 없다.</summary>
        UpToDate,

        /// <summary>카탈로그가 바뀌어 시작 라벨과 다른 라벨에 받을 것이 있다.</summary>
        UpdateAvailable,

        /// <summary>서버에 닿지 않지만 지난번에 다 받아 두었다.</summary>
        OfflineWithCache,

        /// <summary>서버에 닿지 않고 받아 둔 것도 없다(첫 실행).</summary>
        OfflineFirstRun,
    }

    /// <summary>
    /// fake 제공사의 시나리오. 정적이라 서비스를 다시 만들어도(앱 재시작 흉내) 받은 양이 남는다.
    /// 테스트 메뉴와 테스트 씬이 바꾼다. 흉내 낸 실패는 SdkCode SIMULATED로 실제 장애와 구분한다.
    /// </summary>
    public static class FakeContent
    {
        public const long DefaultBootBytes = 24L * 1024 * 1024;
        public const long DefaultLabelBytes = 8L * 1024 * 1024;
        public const long DefaultBytesPerSecond = 6L * 1024 * 1024;

        private const int ModeCount = 5;

        private static readonly Dictionary<string, long> s_downloaded = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Object> s_assets = new Dictionary<string, Object>(StringComparer.Ordinal);

        public static FakeContentMode Mode { get; set; }

        public static bool IsSimulated => Mode != FakeContentMode.PassThrough;

        /// <summary>켜면 다음 다운로드가 절반쯤에서 한 번 끊긴다.</summary>
        public static bool FailDownloadOnce { get; set; }

        /// <summary>켜면 로드가 모두 실패한다(Sdk, SIMULATED).</summary>
        public static bool FailLoads { get; set; }

        /// <summary>로드마다 기다리는 시간(초). 늦게 도착한 결과 반환을 재현한다.</summary>
        public static float LoadDelaySeconds { get; set; }

        public static long BootBytes { get; set; } = DefaultBootBytes;

        public static long LabelBytes { get; set; } = DefaultLabelBytes;

        public static long BytesPerSecond { get; set; } = DefaultBytesPerSecond;

        /// <summary>시작 확인(카탈로그 확인)에 걸리는 시간(초).</summary>
        public static float CheckSeconds { get; set; } = 0.6f;

        public static int CatalogChecks { get; private set; }

        public static int Downloads { get; private set; }

        public static void CycleMode() => Mode = (FakeContentMode)(((int)Mode + 1) % ModeCount);

        /// <summary>주소로 돌려줄 리소스를 넣는다. 흉내 모드에서는 여기 있는 것만 로드된다.</summary>
        public static void Register(string address, Object asset)
        {
            if (string.IsNullOrEmpty(address)) return;
            s_assets[address] = asset;
        }

        public static long DownloadedOf(string label) => label != null && s_downloaded.TryGetValue(label, out var done) ? done : 0;

        /// <summary>받은 양과 실패 주입을 지운다(첫 실행). 모드와 넣어 둔 리소스는 남긴다.</summary>
        public static void ResetScenario()
        {
            s_downloaded.Clear();
            FailDownloadOnce = false;
            FailLoads = false;
            LoadDelaySeconds = 0f;
            CatalogChecks = 0;
            Downloads = 0;
        }

        /// <summary>모두 처음 값으로 되돌린다.</summary>
        public static void Clear()
        {
            ResetScenario();
            s_assets.Clear();
            Mode = FakeContentMode.PassThrough;
            BootBytes = DefaultBootBytes;
            LabelBytes = DefaultLabelBytes;
            BytesPerSecond = DefaultBytesPerSecond;
            CheckSeconds = 0.6f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Clear();

        internal static void CountCheck() => CatalogChecks++;

        internal static void CountDownload() => Downloads++;

        internal static void SetDownloaded(string label, long bytes) => s_downloaded[label] = bytes;

        internal static void Forget(string label) => s_downloaded.Remove(label);

        internal static bool TryAsset(string address, out Object asset) => s_assets.TryGetValue(address ?? string.Empty, out asset);
    }

    /// <summary>
    /// 가짜 리소스 제공사. 기본(PassThrough)은 실제 Addressables를 그대로 쓰고, 시나리오를 고르면 오프라인, 업데이트, 다운로드 끊김, 로드 실패와 지연을 흉내 낸다.
    /// 흉내 낸 다운로드는 시간이 흐르는 것처럼 조금씩 받는다.
    /// </summary>
    public sealed class FakeContentProvider : ContentProviderBase
    {
        public const string Id = "fake";

        private const float Step = 0.05f;

        [Preserve]
        public FakeContentProvider(ProviderContext context)
            : base(context)
        {
            Latest = this;
        }

        /// <summary>테스트 씬이 지금 쓰는 제공사를 찾는다.</summary>
        public static FakeContentProvider Latest { get; private set; }

        /// <summary>기다리는 방법. 테스트는 즉시 끝나는 지연을 넣는다.</summary>
        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public override Awaitable<Result> InitializeAsync()
        {
#if PS_SDK_ADDRESSABLES
            if (!FakeContent.IsSimulated) return AddressablesContentOps.InitializeAsync(ProviderId);
#endif
            return AwaitableUtil.Completed(Result.Success);
        }

        public override async Awaitable<Result<bool>> UpdateCatalogAsync()
        {
            FakeContent.CountCheck();
#if PS_SDK_ADDRESSABLES
            if (!FakeContent.IsSimulated) return await AddressablesContentOps.UpdateCatalogAsync(ProviderId);
#endif
            await Delay(FakeContent.CheckSeconds);
            if (IsOffline) return Result<bool>.Fail(Offline());
            return Result<bool>.Ok(FakeContent.Mode == FakeContentMode.UpdateAvailable);
        }

        public override async Awaitable<Result<long>> GetDownloadSizeAsync(string label)
        {
#if PS_SDK_ADDRESSABLES
            if (!FakeContent.IsSimulated) return await AddressablesContentOps.GetDownloadSizeAsync(label, ProviderId);
#endif
            await Delay(0f);
            switch (FakeContent.Mode)
            {
                case FakeContentMode.PassThrough:
                case FakeContentMode.UpToDate:
                    return Result<long>.Ok(0);
                case FakeContentMode.OfflineWithCache:
                    return Result<long>.Ok(0);
                case FakeContentMode.OfflineFirstRun:
                    return Result<long>.Fail(Offline());
                default:
                    return Result<long>.Ok(Remaining(label));
            }
        }

        public override async Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress)
        {
#if PS_SDK_ADDRESSABLES
            if (!FakeContent.IsSimulated) return await AddressablesContentOps.DownloadAsync(label, progress, ProviderId);
#endif
            FakeContent.CountDownload();
            if (IsOffline) return Result.Fail(Offline());
            if (FakeContent.Mode != FakeContentMode.UpdateAvailable)
            {
                progress?.Invoke(new DownloadProgress(0, 0));
                return Result.Success;
            }

            var total = TotalOf(label);
            var failAt = FakeContent.FailDownloadOnce ? total / 2 : long.MaxValue;
            var done = FakeContent.DownloadedOf(label);
            progress?.Invoke(new DownloadProgress(done, total));

            var chunk = Math.Max(1L, (long)(FakeContent.BytesPerSecond * Step));
            while (done < total)
            {
                await Delay(Step);
                done = Math.Min(total, done + chunk);
                FakeContent.SetDownloaded(label, done);

                if (done >= failAt)
                {
                    FakeContent.FailDownloadOnce = false;
                    return Result.Fail(ErrorKind.Network, "fake: 다운로드가 끊겼다", ProviderId, ContentErrors.Simulated);
                }

                progress?.Invoke(new DownloadProgress(done, total));
            }

            return Result.Success;
        }

        public override void ClearCache(IReadOnlyList<string> labels)
        {
#if PS_SDK_ADDRESSABLES
            if (!FakeContent.IsSimulated)
            {
                AddressablesContentOps.ClearCache(labels);
                return;
            }
#endif
            foreach (var label in labels) FakeContent.Forget(label);
        }

        public override async Awaitable<Result<ContentAsset>> LoadAsync(string address, Type type)
        {
            if (FakeContent.LoadDelaySeconds > 0f) await Delay(FakeContent.LoadDelaySeconds);
            if (FakeContent.FailLoads)
                return Result<ContentAsset>.Fail(ErrorKind.Sdk, $"fake: '{address}' 로드 실패", ProviderId, ContentErrors.Simulated);

            if (FakeContent.TryAsset(address, out var registered))
                return Result<ContentAsset>.Ok(new ContentAsset(registered, null));

#if PS_SDK_ADDRESSABLES
            return await AddressablesContentOps.LoadAsync(address, type, ProviderId);
#else
            return Result<ContentAsset>.Fail(ErrorKind.Sdk, $"fake: '{address}'가 없다(FakeContent.Register)", ProviderId, ContentErrors.NotFound);
#endif
        }

        private static bool IsOffline => FakeContent.Mode == FakeContentMode.OfflineWithCache || FakeContent.Mode == FakeContentMode.OfflineFirstRun;

        private ServiceError Offline() => new ServiceError(ErrorKind.Network, "fake: 서버에 연결할 수 없다", ProviderId, ContentErrors.Simulated);

        private static long TotalOf(string label) => label == PlatformContent.BootLabel ? FakeContent.BootBytes : FakeContent.LabelBytes;

        private static long Remaining(string label) => Math.Max(0, TotalOf(label) - FakeContent.DownloadedOf(label));

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => ProviderRegistry.Register(ContentCategory.Id, Id, context => new FakeContentProvider(context));
    }
}