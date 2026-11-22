using System.Collections.Generic;
using Frenil.PlatformServices.Ads.Fake;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.Tests
{
    /// <summary>
    /// 가짜 제공사(지연 0)로 우선순위 대체를 확인한다. 지연이 없으면 모든 Awaitable이 즉시 끝나므로
    /// 결과를 바로 읽는다.
    /// </summary>
    public sealed class AdServiceTests
    {
        private const string Placement = "reward_daily";

        /// <summary>끝나지 않는 지연. "광고가 아직 화면에 떠 있는" 상태를 만든다.</summary>
        private static readonly System.Func<float, Awaitable> Hanging = _ => new AwaitableCompletionSource().Awaitable;

        private static FakeAdProvider Fake(string id)
        {
            return new FakeAdProvider(new ProviderContext(AdsCategory.Id, id, null, new PlayerContext()))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
        }

        /// <summary>시간 제한과 보상 대기도 즉시 지나가는 지연을 쓴다.</summary>
        private static IAdService Create(params FakeAdProvider[] providers)
        {
            var service = new AdService(new List<AdProviderBase>(providers), 30f, AwaitableUtil.ImmediateDelay);
            Assert.IsTrue(Now(service.InitializeAsync()).IsSuccess);
            return service;
        }

        private static T Now<T>(Awaitable<T> awaitable)
        {
            var awaiter = awaitable.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "Expected the fake flow to complete synchronously.");
            return awaiter.GetResult();
        }

        [Test]
        public void FirstReady_Shows()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("fake-a", result.Value.ProviderId);
            Assert.AreEqual(AdShowOutcome.Completed, result.Value.Outcome);
            StringAssert.StartsWith("fake-a:", result.Value.WatchId);
            Assert.AreEqual(1, a.ShowCount);
            Assert.AreEqual(0, b.ShowCount);
        }

        [Test]
        public void FirstNotReady_SecondShows()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.FailLoad = true;
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("fake-b", result.Value.ProviderId);
            CollectionAssert.AreEqual(new[] { "fake-b" }, result.Value.TriedProviders);
        }

        [Test]
        public void FirstShowFails_FallsBackInSameRequest()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.FailShow = true;
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("fake-b", result.Value.ProviderId);
            CollectionAssert.AreEqual(new[] { "fake-a", "fake-b" }, result.Value.TriedProviders);
        }

        [Test]
        public void Closed_DoesNotFallBack()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.ShowOutcome = AdShowOutcome.Closed;
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(AdShowOutcome.Closed, result.Value.Outcome);
            Assert.AreEqual(0, b.ShowCount);
        }

        [Test]
        public void AllShowFail_GivesSdkErrorWithTriedList()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.FailShow = true;
            b.FailShow = true;
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(ErrorKind.Sdk, result.Error.Kind);
            StringAssert.Contains("fake-a, fake-b", result.Error.Message);
            Assert.AreEqual("FAKE_SHOW", result.Error.SdkCode);
        }

        [Test]
        public void NothingLoaded_GivesNotReady()
        {
            var ads = Create(Fake("fake-a"));

            Assert.IsFalse(ads.IsReady(Placement));
            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.AreEqual(ErrorKind.NotReady, result.Error.Kind);
        }

        [Test]
        public void OneProviderFailsInit_OthersStillWork()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.FailInitialize = true;
            var ads = Create(a, b);

            CollectionAssert.AreEqual(new[] { "fake-b" }, ads.ActiveProviders);
            Now(ads.LoadAsync(Placement));
            Assert.AreEqual("fake-b", Now(ads.ShowRewardedAsync(Placement)).Value.ProviderId);
        }

        [Test]
        public void AllProvidersFailInit_InitFails()
        {
            var a = Fake("fake-a");
            a.FailInitialize = true;
            var service = (IAdService)new AdsModule().CreateService(new List<IProvider> { a });

            var result = Now(service.InitializeAsync());

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(ServiceState.Failed, service.State);
        }

        [Test]
        public void ShownProviderReloads()
        {
            var a = Fake("fake-a");
            var ads = Create(a);
            Now(ads.LoadAsync(Placement));

            Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(ads.IsReady(Placement));
        }

        [Test]
        public void Unsupported_ReturnsNotSupported()
        {
            var ads = (IAdService)new AdsModule().CreateUnsupported();

            Assert.IsFalse(ads.IsSupported);
            Assert.AreEqual(ErrorKind.NotSupported, Now(ads.ShowRewardedAsync(Placement)).Error.Kind);
        }

        // ---------------------------------------------------------------- 엣지케이스

        [Test]
        public void LoadCallbackNeverArrives_TimesOut_OtherProviderStillLoads()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.LoadNeverCompletes = true;
            var ads = Create(a, b);

            Assert.IsTrue(Now(ads.LoadAsync(Placement)).IsSuccess, "b가 준비되면 성공");
            var shown = Now(ads.ShowRewardedAsync(Placement));

            Assert.AreEqual("fake-b", shown.Value.ProviderId);
        }

        [Test]
        public void LoadCallbackNeverArrives_OnlyProvider_GivesNetworkError()
        {
            var a = Fake("fake-a");
            a.LoadNeverCompletes = true;
            var ads = Create(a);

            var result = Now(ads.LoadAsync(Placement));

            Assert.AreEqual(ErrorKind.Network, result.Error.Kind);
            Assert.AreEqual("fake-a", result.Error.ProviderId);
            StringAssert.Contains("timed out", result.Error.Message);
        }

        [Test]
        public void ShowWhileShowing_IsRejected()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            a.ShowDurationSeconds = 5f;
            a.Delay = Hanging;
            var ads = Create(a, b);
            Now(ads.LoadAsync(Placement));

            var first = ads.ShowRewardedAsync(Placement);
            Assert.IsFalse(first.GetAwaiter().IsCompleted, "첫 광고가 아직 떠 있다");

            var second = Now(ads.ShowRewardedAsync(Placement));

            Assert.AreEqual(ErrorKind.NotReady, second.Error.Kind);
            StringAssert.Contains("being shown", second.Error.Message);
            Assert.AreEqual(0, b.ShowCount, "두 번째 광고를 띄우지 않는다");
        }

        [Test]
        public void ExpiredAd_IsNotShown_AndIsReloadedForNextRequest()
        {
            var a = Fake("fake-a");
            var ads = Create(a);
            Now(ads.LoadAsync(Placement));
            var loadsBefore = a.LoadCount;

            a.Expire(Placement);
            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.AreEqual(ErrorKind.NotReady, result.Error.Kind);
            Assert.Greater(a.LoadCount, loadsBefore, "표시 요청 때 다시 불러온다");
            Assert.IsTrue(ads.IsReady(Placement));
            Assert.IsTrue(Now(ads.ShowRewardedAsync(Placement)).IsSuccess);
        }

        [Test]
        public void SameSdkToken_StillGivesUniqueWatchIds()
        {
            var a = Fake("fake-a");
            a.FixedSdkToken = "Placeholder Response ID";
            var ads = Create(a);

            Now(ads.LoadAsync(Placement));
            var first = Now(ads.ShowRewardedAsync(Placement)).Value;
            var second = Now(ads.ShowRewardedAsync(Placement)).Value;

            Assert.AreNotEqual(first.WatchId, second.WatchId);
            StringAssert.Contains("Placeholder Response ID", first.WatchId);
        }

        [Test]
        public void CloseNeverArrives_WithoutReward_FailsWithCloseTimeout()
        {
            var a = Fake("fake-a");
            a.CloseNeverArrives = true;
            a.ShowOutcome = AdShowOutcome.Closed;
            var ads = Create(a);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.AreEqual(ErrorKind.Sdk, result.Error.Kind);
            Assert.AreEqual("CLOSE_TIMEOUT", result.Error.SdkCode);
        }

        [Test]
        public void CloseNeverArrives_AfterReward_IsCompleted()
        {
            var a = Fake("fake-a");
            a.CloseNeverArrives = true;
            var ads = Create(a);
            Now(ads.LoadAsync(Placement));

            var result = Now(ads.ShowRewardedAsync(Placement));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(AdShowOutcome.Completed, result.Value.Outcome);
        }

        [Test]
        public void ProviderStatuses_ShowEachProviderInPriorityOrder()
        {
            var a = Fake("fake-a");
            var b = Fake("fake-b");
            var c = Fake("fake");
            a.FailLoad = true;
            c.FailInitialize = true;
            var ads = Create(a, b, c);
            Now(ads.LoadAsync(Placement));

            var statuses = ads.GetProviderStatuses(Placement);

            Assert.AreEqual(3, statuses.Count);
            Assert.AreEqual("fake-a", statuses[0].ProviderId);
            Assert.IsTrue(statuses[0].Initialized);
            Assert.IsFalse(statuses[0].Ready, "불러오기 실패");
            Assert.IsTrue(statuses[1].Ready);
            Assert.AreEqual("fake", statuses[2].ProviderId);
            Assert.IsFalse(statuses[2].Initialized, "초기화 실패한 제공사도 목록에 나온다");
        }

        [Test]
        public void AfterShowFinishes_NextShowIsAllowed()
        {
            var a = Fake("fake-a");
            var ads = Create(a);
            Now(ads.LoadAsync(Placement));

            Assert.IsTrue(Now(ads.ShowRewardedAsync(Placement)).IsSuccess);
            Assert.IsTrue(Now(ads.ShowRewardedAsync(Placement)).IsSuccess, "표시가 끝나면 진행 중 표시가 풀린다");
        }
    }
}
