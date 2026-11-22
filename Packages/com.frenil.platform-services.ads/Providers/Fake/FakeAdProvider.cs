using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Ads.Fake
{
    /// <summary>
    /// SDK 없이 동작하는 가짜 광고 제공사. "fake", "fake-a", "fake-b" 세 ID로 등록해
    /// 여러 제공사의 우선순위 대체를 SDK 없이 시험한다.
    /// 시나리오는 설정 에셋으로 정하고, 테스트와 디버그 패널은 속성을 직접 바꾼다.
    /// </summary>
    public sealed class FakeAdProvider : AdProviderBase
    {
        public static readonly IReadOnlyList<string> Ids = new[] { "fake", "fake-a", "fake-b" };

        private readonly HashSet<string> _loaded = new HashSet<string>(StringComparer.Ordinal);

        [Preserve]
        public FakeAdProvider(ProviderContext context)
            : base(context)
        {
            var settings = context.GetSettings<FakeAdSettings>();
            if (settings == null) return;

            FailInitialize = settings.FailInitialize;
            FailLoad = settings.FailLoad;
            FailShow = settings.FailShow;
            ShowOutcome = settings.ShowOutcome;
            LoadDelaySeconds = settings.LoadDelaySeconds;
        }

        public bool FailInitialize { get; set; }

        public bool FailLoad { get; set; }

        public bool FailShow { get; set; }

        public AdShowOutcome ShowOutcome { get; set; } = AdShowOutcome.Completed;

        public float LoadDelaySeconds { get; set; }

        /// <summary>표시 횟수. 테스트에서 어느 제공사가 표시했는지 확인한다.</summary>
        public int ShowCount { get; private set; }

        public override Awaitable<Result> InitializeAsync()
        {
            return Completed(FailInitialize
                ? Result.Fail(ErrorKind.Sdk, "Fake initialize failure.", ProviderId, "FAKE_INIT")
                : Result.Success);
        }

        public override bool IsReady(string placement) => _loaded.Contains(placement);

        public override async Awaitable<Result> LoadAsync(string placement)
        {
            if (LoadDelaySeconds > 0f) await Awaitable.WaitForSecondsAsync(LoadDelaySeconds);

            if (FailLoad) return Result.Fail(ErrorKind.Sdk, "Fake load failure.", ProviderId, "FAKE_LOAD");

            _loaded.Add(placement);
            return Result.Success;
        }

        public override Awaitable<Result<AdProviderShowResult>> ShowRewardedAsync(string placement)
        {
            if (!_loaded.Remove(placement))
            {
                return Completed(Result<AdProviderShowResult>.Fail(ErrorKind.NotReady, "Fake ad is not loaded.", ProviderId));
            }

            if (FailShow)
            {
                return Completed(Result<AdProviderShowResult>.Fail(ErrorKind.Sdk, "Fake show failure.", ProviderId, "FAKE_SHOW"));
            }

            ShowCount++;
            var token = Guid.NewGuid().ToString("N");
            return Completed(Result<AdProviderShowResult>.Ok(new AdProviderShowResult(ShowOutcome, token)));
        }

        private static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            foreach (var id in Ids)
            {
                ProviderRegistry.Register(AdsCategory.Id, id, context => new FakeAdProvider(context));
            }
        }
    }
}
