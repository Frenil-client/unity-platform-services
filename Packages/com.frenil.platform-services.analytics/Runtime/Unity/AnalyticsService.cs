using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>수집 동의 저장소.</summary>
    public interface IConsentStore
    {
        string Load();

        void Save(string data);
    }

    public sealed class FileConsentStore : IConsentStore
    {
        public FileConsentStore(string path = null)
        {
            Path = path ?? System.IO.Path.Combine(Application.persistentDataPath, "platform-services", "analytics-consent.txt");
        }

        public string Path { get; }

        public string Load() => File.Exists(Path) ? File.ReadAllText(Path) : null;

        public void Save(string data)
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(Path, data ?? string.Empty);
        }
    }

    public sealed class MemoryConsentStore : IConsentStore
    {
        public string Data { get; set; }

        public string Load() => Data;

        public void Save(string data) => Data = data;
    }

    /// <summary>분석 서비스가 쓰는 바깥 값. 기본값은 PlatformAnalytics 설정을 읽고, 테스트는 갈아 끼운다.</summary>
    internal sealed class AnalyticsDependencies
    {
        public Func<AnalyticsSchema> Schema = () => PlatformAnalytics.Schema;
        public Func<IConsentStore> Store = () => PlatformAnalytics.ConsentStore;
        public Func<IPlayerContext> Player = () => PlatformServices.Player;
        public Func<float, Awaitable> Delay = AwaitableUtil.RealtimeDelay;
        public float SendTimeoutSeconds = 5f;

        /// <summary>개발 빌드의 오류 로그(스키마에 없는 이벤트 등). 출시 빌드는 남기지 않는다.</summary>
        public Action<string> LogError = message =>
        {
            if (Debug.isDebugBuild) Debug.LogError($"[PlatformServices.Analytics] {message}");
        };

        public Action<string> LogWarning = message =>
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices.Analytics] {message}");
        };

        /// <summary>공통 이벤트 통로를 받는다. 테스트는 끈다.</summary>
        public bool ListenPlatformEvents = true;
    }

    /// <summary>
    /// 동시 전송 (SPEC 5.3, 5.6, 6.2): 동의 확인 → 스키마 검사 → 제공사마다 이름 매핑 → 모든 제공사로 동시에 보냄.
    /// 한 제공사가 실패하거나 늦어도 다른 제공사 전송은 계속한다. 매핑이 없는 제공사는 건너뛴다.
    /// </summary>
    internal sealed class AnalyticsService : PlatformServiceBase, IAnalyticsService, IDisposable
    {
        private readonly List<AnalyticsProviderBase> _providers;
        private readonly List<AnalyticsProviderBase> _active = new List<AnalyticsProviderBase>();
        private readonly List<string> _activeIds = new List<string>();
        private readonly HashSet<string> _warnedMissing = new HashSet<string>(StringComparer.Ordinal);
        private readonly AnalyticsDependencies _deps;
        private readonly ConsentGate _consent = new ConsentGate();
        private IConsentStore _store;
        private IPlayerContext _player;
        private IDisposable _recording;

        public AnalyticsService(IReadOnlyList<AnalyticsProviderBase> providers, AnalyticsDependencies deps = null)
            : base(null)
        {
            _providers = new List<AnalyticsProviderBase>(providers);
            _deps = deps ?? new AnalyticsDependencies();
        }

        public override IReadOnlyList<string> ActiveProviders => _activeIds;

        /// <summary>초기화 전에도 저장된 동의를 읽는다. 게임이 서비스 초기화 전에 동의를 물을 수 있다(SPEC 5.3 초기화 1단계).</summary>
        public ConsentState Consent
        {
            get
            {
                EnsureConsentLoaded();
                return _consent.State;
            }
        }

        public int DroppedCount => _consent.DroppedCount;

        private static readonly AnalyticsSchema s_defaultSchema = new AnalyticsSchema().AddPlatformEvents();

        /// <summary>게임이 스키마를 주지 않으면 패키지가 내보내는 공통 이벤트만 받는다.</summary>
        private AnalyticsSchema Schema => _deps.Schema() ?? s_defaultSchema;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            EnsureConsentLoaded();

            var running = new List<(AnalyticsProviderBase provider, Awaitable<Result> task)>(_providers.Count);
            foreach (var provider in _providers) running.Add((provider, InitSafe(provider)));

            ServiceError firstError = null;
            foreach (var (provider, task) in running)
            {
                Result result;
                try
                {
                    result = await task;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    result = Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId);
                }

                if (result.IsSuccess)
                {
                    _active.Add(provider);
                    _activeIds.Add(provider.ProviderId);
                }
                else
                {
                    firstError ??= result.Error;
                    _deps.LogWarning($"Provider '{provider.ProviderId}' failed to initialize: {result.Error}");
                }
            }

            if (_active.Count == 0) return Result.Fail(firstError ?? new ServiceError(ErrorKind.Sdk, "No analytics provider initialized."));

            _player = _deps.Player();
            foreach (var provider in _active)
            {
                Safe(provider, p => p.SetCollectionEnabled(_consent.Allows));
                Safe(provider, p => p.SetUserId(_player?.PlayerId));
            }

            if (_player != null) _player.PlayerIdChanged += OnPlayerIdChanged;
            return Result.Success;
        }

        /// <summary>Ready가 된 뒤 기록자로 등록한다. 초기화 전에 나간 공통 이벤트(자동 로그인 등)가 여기서 기록된다.</summary>
        protected override void OnReady()
        {
            if (_deps.ListenPlatformEvents) _recording = PlatformEvents.Record(OnPlatformEvent);
        }

        public void Dispose()
        {
            if (_player != null) _player.PlayerIdChanged -= OnPlayerIdChanged;
            _recording?.Dispose();
            _recording = null;
            _player = null;
        }

        public void SetConsent(ConsentState state)
        {
            EnsureConsentLoaded();
            if (!_consent.Set(state)) return;
            Save(ConsentGate.Serialize(state));
            foreach (var provider in _active) Safe(provider, p => p.SetCollectionEnabled(_consent.Allows));
        }

        public void Track(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            _ = TrackAsync(eventName, parameters);
        }

        public event Action<TrackReport> Tracked;

        public async Awaitable<TrackReport> TrackAsync(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            var report = await SendToProvidersAsync(eventName, parameters);
            try
            {
                Tracked?.Invoke(report);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            return report;
        }

        private async Awaitable<TrackReport> SendToProvidersAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            if (State != ServiceState.Ready) return new TrackReport(eventName, true, null, null);

            // 1. 동의 전 이벤트는 버린다. 보관했다가 동의 뒤에 보내지 않는다.
            if (!_consent.TryPass()) return new TrackReport(eventName, true, null, null);

            // 2. 스키마 검사. 맞지 않으면 어떤 제공사로도 보내지 않는다.
            var issues = Schema.Validate(eventName, parameters);
            if (issues.Count > 0)
            {
                _deps.LogError($"Event '{eventName}' does not match the schema: {string.Join(", ", issues)}");
                return new TrackReport(eventName, false, issues, null);
            }

            // 3. 제공사마다 이름을 바꿔 동시에 보낸다.
            var running = new List<(AnalyticsProviderBase provider, string name, Awaitable<Result> task)>(_active.Count);
            var results = new List<ProviderTrackResult>(_active.Count);
            foreach (var provider in _active)
            {
                if (!provider.Mapping.TryResolve(eventName, out var providerName))
                {
                    if (_warnedMissing.Add(provider.ProviderId + "/" + eventName))
                    {
                        _deps.LogWarning($"Provider '{provider.ProviderId}' has no mapping for '{eventName}'. Not sent to it.");
                    }

                    results.Add(new ProviderTrackResult(provider.ProviderId, TrackOutcome.SkippedNoMapping, null, null));
                    continue;
                }

                running.Add((provider, providerName, SendSafe(provider, providerName, parameters)));
            }

            foreach (var (provider, name, task) in running)
            {
                Result result;
                try
                {
                    result = await task;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    result = Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId);
                }

                results.Add(result.IsSuccess
                    ? new ProviderTrackResult(provider.ProviderId, TrackOutcome.Sent, name, null)
                    : new ProviderTrackResult(provider.ProviderId, TrackOutcome.Failed, name, result.Error));
                if (!result.IsSuccess) _deps.LogWarning($"Provider '{provider.ProviderId}' failed to send '{name}': {result.Error}");
            }

            return new TrackReport(eventName, false, null, results);
        }

        public IReadOnlyDictionary<string, IReadOnlyList<SchemaIssue>> CheckMappings()
        {
            var report = new Dictionary<string, IReadOnlyList<SchemaIssue>>(StringComparer.Ordinal);
            var schema = Schema;
            foreach (var provider in _providers) report[provider.ProviderId] = MappingCheck.Check(schema, provider.Mapping, provider.NameRule);
            return report;
        }

        private void OnPlatformEvent(PlatformEvent e)
        {
            // 게임 스키마에 넣은 공통 이벤트만 기록한다. 넣지 않았으면 조용히 넘긴다.
            if (State != ServiceState.Ready || !Schema.Contains(e.Name)) return;
            Track(e.Name, e.Parameters);
        }

        private void OnPlayerIdChanged(string playerId)
        {
            foreach (var provider in _active) Safe(provider, p => p.SetUserId(playerId));
        }

        private Awaitable<Result> SendSafe(AnalyticsProviderBase provider, string name, IReadOnlyDictionary<string, object> parameters)
        {
            Awaitable<Result> task;
            try
            {
                task = provider.SendAsync(name, parameters);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId));
            }

            var timeout = _deps.SendTimeoutSeconds;
            return AwaitableUtil.WithTimeout(task, timeout,
                () => Result.Fail(ErrorKind.Network, $"Send timed out after {timeout:0.#}s.", provider.ProviderId), _deps.Delay);
        }

        private static Awaitable<Result> InitSafe(AnalyticsProviderBase provider)
        {
            try
            {
                return provider.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId));
            }
        }

        private static void Safe(AnalyticsProviderBase provider, Action<AnalyticsProviderBase> action)
        {
            try
            {
                action(provider);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void EnsureConsentLoaded()
        {
            if (_store != null) return;
            _store = _deps.Store() ?? new FileConsentStore();
            _consent.Set(ConsentGate.Deserialize(LoadSafe()));
        }

        private string LoadSafe()
        {
            try
            {
                return _store.Load();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        private void Save(string data)
        {
            try
            {
                _store?.Save(data);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    internal sealed class UnsupportedAnalyticsService : UnsupportedServiceBase, IAnalyticsService
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<SchemaIssue>> s_empty =
            new Dictionary<string, IReadOnlyList<SchemaIssue>>();

        public UnsupportedAnalyticsService() : base(AnalyticsCategory.Id)
        {
        }

        public ConsentState Consent => ConsentState.Unknown;

        public event Action<TrackReport> Tracked
        {
            add { }
            remove { }
        }

        public int DroppedCount => 0;

        public void SetConsent(ConsentState state)
        {
        }

        public void Track(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
        }

        public Awaitable<TrackReport> TrackAsync(string eventName, IReadOnlyDictionary<string, object> parameters = null) =>
            Completed(new TrackReport(eventName, true, null, null));

        public IReadOnlyDictionary<string, IReadOnlyList<SchemaIssue>> CheckMappings() => s_empty;
    }
}
