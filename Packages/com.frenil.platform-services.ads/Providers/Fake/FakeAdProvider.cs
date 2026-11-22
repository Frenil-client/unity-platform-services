using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Ads.Fake
{
    /// <summary>
    /// SDK 없이 동작하는 가짜 광고 제공사. "fake", "fake-a", "fake-b" 세 ID로 등록해
    /// 여러 제공사의 우선순위 대체를 SDK 없이 시험한다.
    /// 실제 어댑터와 같은 RewardedShowTracker를 써서 콜백 순서, 누락, 스레드 문제를 재현한다.
    /// 시나리오는 설정 에셋으로 정하고, 테스트와 디버그 패널은 속성을 직접 바꾼다.
    /// </summary>
    public sealed class FakeAdProvider : AdProviderBase
    {
        public static readonly IReadOnlyList<string> Ids = new[] { "fake", "fake-a", "fake-b" };

        private static readonly Dictionary<string, FakeAdProvider> s_latest = new Dictionary<string, FakeAdProvider>(StringComparer.Ordinal);

        private readonly HashSet<string> _loaded = new HashSet<string>(StringComparer.Ordinal);

        [Preserve]
        public FakeAdProvider(ProviderContext context)
            : base(context)
        {
            s_latest[context.ProviderId] = this;
            ApplySettings(context.GetSettings<FakeAdSettings>());
        }

        /// <summary>
        /// 이 ID로 가장 최근에 만들어진 인스턴스. 디버그 패널과 샘플이 실행 중에 시나리오를 바꿀 때 쓴다. 없으면 null.
        /// </summary>
        public static FakeAdProvider Latest(string providerId)
        {
            return s_latest.TryGetValue(providerId, out var provider) ? provider : null;
        }

        /// <summary>모든 시나리오를 끄고 설정 에셋 값으로 되돌린다.</summary>
        public void ResetScenario()
        {
            FailInitialize = false;
            FailLoad = false;
            LoadNeverCompletes = false;
            LoadDelaySeconds = 0f;
            FailShow = false;
            ShowOutcome = AdShowOutcome.Completed;
            ShowDurationSeconds = 0f;
            RewardAfterCloseSeconds = -1f;
            CloseNeverArrives = false;
            CallbacksFromBackgroundThread = false;
            FixedSdkToken = null;
            ApplySettings(Context.GetSettings<FakeAdSettings>());
        }

        private void ApplySettings(FakeAdSettings settings)
        {
            if (settings == null) return;

            FailInitialize = settings.FailInitialize;
            FailLoad = settings.FailLoad;
            LoadNeverCompletes = settings.LoadNeverCompletes;
            LoadDelaySeconds = settings.LoadDelaySeconds;
            FailShow = settings.FailShow;
            ShowOutcome = settings.ShowOutcome;
            ShowDurationSeconds = settings.ShowDurationSeconds;
            RewardAfterCloseSeconds = settings.RewardAfterCloseSeconds;
            CloseNeverArrives = settings.CloseNeverArrives;
            CallbacksFromBackgroundThread = settings.CallbacksFromBackgroundThread;
            FixedSdkToken = string.IsNullOrEmpty(settings.FixedSdkToken) ? null : settings.FixedSdkToken;
        }

        public bool FailInitialize { get; set; }

        public bool FailLoad { get; set; }

        public bool LoadNeverCompletes { get; set; }

        public float LoadDelaySeconds { get; set; }

        public bool FailShow { get; set; }

        public AdShowOutcome ShowOutcome { get; set; } = AdShowOutcome.Completed;

        public float ShowDurationSeconds { get; set; }

        /// <summary>음수면 닫히기 전에 보상. 0 이상이면 닫힌 뒤 이만큼 늦게 보상.</summary>
        public float RewardAfterCloseSeconds { get; set; } = -1f;

        public bool CloseNeverArrives { get; set; }

        public bool CallbacksFromBackgroundThread { get; set; }

        /// <summary>null이면 표시마다 새 SDK 값.</summary>
        public string FixedSdkToken { get; set; }

        /// <summary>지연 함수. 테스트는 AwaitableUtil.ImmediateDelay로 바꿔 즉시 진행한다.</summary>
        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        /// <summary>표시 횟수. 테스트에서 어느 제공사가 표시했는지 확인한다.</summary>
        public int ShowCount { get; private set; }

        /// <summary>불러오기 호출 횟수.</summary>
        public int LoadCount { get; private set; }

        /// <summary>불러온 광고를 만료시킨다. 실제 SDK에서 광고가 오래돼 표시할 수 없게 된 상황.</summary>
        public void Expire(string placement) => _loaded.Remove(placement);

        public override Awaitable<Result> InitializeAsync()
        {
            return AwaitableUtil.Completed(FailInitialize
                ? Result.Fail(ErrorKind.Sdk, "Fake initialize failure.", ProviderId, "FAKE_INIT")
                : Result.Success);
        }

        public override bool IsReady(string placement) => _loaded.Contains(placement);

        public override Awaitable<Result> LoadAsync(string placement)
        {
            LoadCount++;
            if (LoadNeverCompletes) return AwaitableUtil.Never<Result>();
            return LoadAfterDelayAsync(placement);
        }

        private async Awaitable<Result> LoadAfterDelayAsync(string placement)
        {
            if (LoadDelaySeconds > 0f) await Delay(LoadDelaySeconds);
            if (FailLoad) return Result.Fail(ErrorKind.Sdk, "Fake load failure.", ProviderId, "FAKE_LOAD");

            _loaded.Add(placement);
            return Result.Success;
        }

        public override Awaitable<Result<AdProviderShowResult>> ShowRewardedAsync(string placement)
        {
            if (!_loaded.Remove(placement))
            {
                return AwaitableUtil.Completed(
                    Result<AdProviderShowResult>.Fail(ErrorKind.NotReady, "Fake ad is not loaded.", ProviderId));
            }

            if (FailShow)
            {
                return AwaitableUtil.Completed(
                    Result<AdProviderShowResult>.Fail(ErrorKind.Sdk, "Fake show failure.", ProviderId, "FAKE_SHOW"));
            }

            ShowCount++;
            var token = FixedSdkToken ?? Guid.NewGuid().ToString("N");
            var tracker = new RewardedShowTracker(ProviderId, token, Delay);
            _ = PlayAsync(tracker);
            tracker.StartWatchdog();
            return tracker.Completion;
        }

        /// <summary>SDK가 광고를 보여 주고 콜백을 보내는 과정을 흉내 낸다.</summary>
        private async Awaitable PlayAsync(RewardedShowTracker tracker)
        {
            if (ShowDurationSeconds > 0f) await Delay(ShowDurationSeconds);

            var completed = ShowOutcome == AdShowOutcome.Completed;
            if (completed && RewardAfterCloseSeconds < 0f) Fire(tracker.OnRewarded);
            if (!CloseNeverArrives) Fire(tracker.OnClosed);

            if (completed && RewardAfterCloseSeconds >= 0f)
            {
                if (RewardAfterCloseSeconds > 0f) await Delay(RewardAfterCloseSeconds);
                Fire(tracker.OnRewarded);
            }
        }

        private void Fire(Action callback)
        {
            if (CallbacksFromBackgroundThread) Task.Run(callback);
            else callback();
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            s_latest.Clear();
            foreach (var id in Ids)
            {
                ProviderRegistry.Register(AdsCategory.Id, id, context => new FakeAdProvider(context));
            }
        }
    }
}
