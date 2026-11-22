using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Frenil.PlatformServices.Ads.Fake;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Frenil.PlatformServices.Ads.Tests
{
    /// <summary>실제 시간과 스레드가 필요한 광고 엣지케이스. 가짜 제공사로 재현한다 (실제 SDK 확인과 구분).</summary>
    public sealed class AdTimingPlayModeTests
    {
        private const string Placement = "reward_daily";
        private float _grace;
        private float _closeTimeout;

        [SetUp]
        public void SetUp()
        {
            _grace = RewardedShowTracker.RewardGraceSeconds;
            _closeTimeout = RewardedShowTracker.CloseTimeoutSeconds;
        }

        [TearDown]
        public void TearDown()
        {
            RewardedShowTracker.RewardGraceSeconds = _grace;
            RewardedShowTracker.CloseTimeoutSeconds = _closeTimeout;
        }

        private static FakeAdProvider Fake(string id)
        {
            return new FakeAdProvider(new ProviderContext(AdsCategory.Id, id, null, new PlayerContext()));
        }

        private static IEnumerator Wait<T>(Awaitable<T> task, float timeoutSeconds, Action<T> done)
        {
            var awaiter = task.GetAwaiter();
            var end = Time.realtimeSinceStartup + timeoutSeconds;
            while (!awaiter.IsCompleted && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(awaiter.IsCompleted, "timeout");
            done(awaiter.GetResult());
        }

        private static IEnumerator Ready(IAdService ads)
        {
            yield return Wait(ads.InitializeAsync(), 5f, r => Assert.IsTrue(r.IsSuccess, r.ToString()));
            yield return Wait(ads.LoadAsync(Placement), 5f, r => Assert.IsTrue(r.IsSuccess, r.ToString()));
        }

        [UnityTest]
        public IEnumerator RewardShortlyAfterClose_IsCompleted()
        {
            RewardedShowTracker.RewardGraceSeconds = 0.5f;
            var a = Fake("fake-a");
            a.RewardAfterCloseSeconds = 0.2f;
            var ads = new AdService(new List<AdProviderBase> { a }, 5f);
            yield return Ready(ads);

            Result<AdShowResult> shown = default;
            yield return Wait(ads.ShowRewardedAsync(Placement), 5f, r => shown = r);

            Assert.AreEqual(AdShowOutcome.Completed, shown.Value.Outcome);
        }

        [UnityTest]
        public IEnumerator RewardLongAfterClose_IsClosed()
        {
            // 허용 시간보다 늦은 보상은 받지 않는다. 알려진 한계로 매뉴얼에 적는다.
            RewardedShowTracker.RewardGraceSeconds = 0.2f;
            var a = Fake("fake-a");
            a.RewardAfterCloseSeconds = 0.8f;
            var ads = new AdService(new List<AdProviderBase> { a }, 5f);
            yield return Ready(ads);

            Result<AdShowResult> shown = default;
            yield return Wait(ads.ShowRewardedAsync(Placement), 5f, r => shown = r);

            Assert.AreEqual(AdShowOutcome.Closed, shown.Value.Outcome);
        }

        [UnityTest]
        public IEnumerator CallbacksFromBackgroundThread_ResultArrivesOnMainThread()
        {
            var mainThread = Thread.CurrentThread.ManagedThreadId;
            var a = Fake("fake-a");
            a.CallbacksFromBackgroundThread = true;
            a.ShowDurationSeconds = 0.1f;
            var ads = new AdService(new List<AdProviderBase> { a }, 5f);
            yield return Ready(ads);

            var continuationThread = -1;
            Result<AdShowResult> shown = default;
            yield return Wait(ShowAndRecordThread(ads, id => continuationThread = id), 5f, r => shown = r);

            Assert.IsTrue(shown.IsSuccess, shown.ToString());
            Assert.AreEqual(AdShowOutcome.Completed, shown.Value.Outcome);
            Assert.AreEqual(mainThread, continuationThread, "게임 코드는 메인 스레드에서 결과를 받는다");
        }

        private static async Awaitable<Result<AdShowResult>> ShowAndRecordThread(IAdService ads, Action<int> record)
        {
            var result = await ads.ShowRewardedAsync(Placement);
            record(Thread.CurrentThread.ManagedThreadId);
            return result;
        }

        [UnityTest]
        public IEnumerator LoadCallbackNeverArrives_TimesOutInRealTime()
        {
            var a = Fake("fake-a");
            a.LoadNeverCompletes = true;
            var ads = new AdService(new List<AdProviderBase> { a }, 0.3f);
            yield return Wait(ads.InitializeAsync(), 5f, r => Assert.IsTrue(r.IsSuccess));

            var started = Time.realtimeSinceStartup;
            Result load = default;
            yield return Wait(ads.LoadAsync(Placement), 5f, r => load = r);

            Assert.AreEqual(ErrorKind.Network, load.Error.Kind);
            Assert.GreaterOrEqual(Time.realtimeSinceStartup - started, 0.25f);
        }

        [UnityTest]
        public IEnumerator CloseNeverArrives_WatchdogDecidesInRealTime()
        {
            RewardedShowTracker.CloseTimeoutSeconds = 0.3f;
            var a = Fake("fake-a");
            a.CloseNeverArrives = true;
            a.ShowOutcome = AdShowOutcome.Closed;
            var ads = new AdService(new List<AdProviderBase> { a }, 5f);
            yield return Ready(ads);

            Result<AdShowResult> shown = default;
            yield return Wait(ads.ShowRewardedAsync(Placement), 5f, r => shown = r);

            Assert.AreEqual("CLOSE_TIMEOUT", shown.Error.SdkCode);
        }
    }
}
