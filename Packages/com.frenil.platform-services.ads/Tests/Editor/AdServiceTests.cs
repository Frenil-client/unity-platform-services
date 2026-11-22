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

        private static FakeAdProvider Fake(string id)
        {
            return new FakeAdProvider(new ProviderContext(AdsCategory.Id, id, null, new PlayerContext()));
        }

        private static IAdService Create(params FakeAdProvider[] providers)
        {
            var service = (IAdService)new AdsModule().CreateService(new List<IProvider>(providers));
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
    }
}
