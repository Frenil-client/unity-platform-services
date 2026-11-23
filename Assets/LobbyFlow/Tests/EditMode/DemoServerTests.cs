using System;
using System.IO;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using LobbyFlow.Platform;
using NUnit.Framework;
using UnityEngine;

namespace LobbyFlow.Tests
{
    /// <summary>로비 데모 서버: 기록이 파일에 남는 계정·광고 보상·결제·클리어 규칙.</summary>
    public sealed class DemoServerTests
    {
        private string _path;
        private DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "lobby-demo-" + Guid.NewGuid().ToString("N") + ".json");
            _now = new DateTime(2026, 11, 24, 3, 0, 0, DateTimeKind.Utc);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(_path)) File.Delete(_path);
        }

        private DemoServer NewServer() => new(_path, () => _now) { ResponseSeconds = 0f };

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        private static string SignIn(DemoServer server, string userId)
        {
            var result = Run(server.VerifyLoginAsync(new AuthVerifyRequest("fake", userId, $"fake-token|{userId}|1")));
            Assert.IsTrue(result.IsSuccess, result.ToString());
            return result.Value.PlayerId;
        }

        private static Result<AdRewardGrant> Ad(DemoServer server, string playerId, string watchId) =>
            Run(server.GrantAsync(new AdRewardClaim(watchId, "reward_daily", "fake-a", playerId)));

        private static Result<PurchaseGrant> Buy(DemoServer server, string playerId, string productId, string tx)
        {
            var order = Run(server.CreateOrderAsync(productId, playerId));
            if (!order.IsSuccess) return Result<PurchaseGrant>.Fail(order.Error);
            return Run(server.GrantAsync(new PurchaseGrantRequest(tx, productId, "fake", playerId, order.Value.OrderId, $"{{\"transactionId\":\"{tx}\"}}")));
        }

        [Test]
        public void SameAccount_SamePlayer_AfterRestart()
        {
            var first = SignIn(NewServer(), "demo-a");
            var other = SignIn(NewServer(), "demo-b");

            var restarted = NewServer();
            Assert.AreEqual(first, SignIn(restarted, "demo-a"), "앱을 다시 켜도 같은 계정은 같은 사용자");
            Assert.AreNotEqual(first, other);
        }

        [Test]
        public void LinkGuest_AccountSignsInToGuestProgress()
        {
            var server = NewServer();
            var guest = SignIn(server, "anon-001");
            Ad(server, guest, "w1");

            Assert.IsTrue(server.LinkAccount(guest, "fake", "demo-a").IsSuccess);
            Assert.AreEqual(guest, SignIn(server, "demo-a"));
            Assert.AreEqual(DemoServer.AdReward, server.GemsOf(guest));

            var other = SignIn(server, "anon-002");
            Assert.AreEqual("ACCOUNT_IN_USE", server.LinkAccount(other, "fake", "demo-a").Error.SdkCode, "이미 진행이 있는 계정");
        }

        [Test]
        public void AdReward_OncePerWatch_DailyLimit_ResetsNextDay()
        {
            var server = NewServer();
            var player = SignIn(server, "demo-a");

            for (var i = 0; i < DemoServer.DailyAdLimit; i++) Assert.IsTrue(Ad(server, player, "w" + i).IsSuccess);
            Assert.IsTrue(Ad(server, player, "w0").Value.AlreadyGranted, "같은 시청은 한 번만");
            Assert.AreEqual("DAILY_LIMIT", Ad(server, player, "w-over").Error.SdkCode);
            Assert.AreEqual(0, server.AdsLeftToday(player));
            Assert.AreEqual(DemoServer.AdReward * DemoServer.DailyAdLimit, server.GemsOf(player));

            _now = _now.AddDays(1);
            Assert.AreEqual(DemoServer.DailyAdLimit, NewServer().AdsLeftToday(player), "다음 날 다시 5번(파일에서 읽어도)");
        }

        [Test]
        public void Purchases_GemsStarterOnceRemoveAdsOwned()
        {
            var server = NewServer();
            var player = SignIn(server, "demo-a");

            Assert.IsTrue(Buy(server, player, DemoServer.GemPack, "t1").IsSuccess);
            Assert.IsTrue(Buy(server, player, DemoServer.GemPack, "t1").Value.AlreadyGranted, "같은 거래는 한 번만");
            Assert.IsTrue(Buy(server, player, DemoServer.StarterPack, "t2").IsSuccess);
            Assert.AreEqual("SOLD_OUT", Buy(server, player, DemoServer.StarterPack, "t3").Error.SdkCode);
            Assert.IsTrue(Buy(server, player, DemoServer.RemoveAds, "t4").IsSuccess);
            Assert.AreEqual("ALREADY_OWNED", Buy(server, player, DemoServer.RemoveAds, "t5").Error.SdkCode);

            var restarted = NewServer();
            Assert.AreEqual(600, restarted.GemsOf(player));
            Assert.IsTrue(restarted.OwnsRemoveAds(player));
            Assert.IsTrue(restarted.BoughtStarter(player));
        }

        [Test]
        public void Offline_AndDroppedGrants_FailAsNetwork_ThenSucceed()
        {
            var server = NewServer();
            var player = SignIn(server, "demo-a");

            server.Offline = true;
            Assert.AreEqual(ErrorKind.Network, Ad(server, player, "w1").Error.Kind);
            Assert.AreEqual(ErrorKind.Network, Run(server.VerifyLoginAsync(new AuthVerifyRequest("fake", "demo-a", "fake-token|demo-a|2"))).Error.Kind);
            server.Offline = false;

            server.DropGrantRequests = 2;
            Assert.AreEqual(ErrorKind.Network, Ad(server, player, "w1").Error.Kind);
            Assert.AreEqual(ErrorKind.Network, Ad(server, player, "w1").Error.Kind);
            Assert.IsTrue(Ad(server, player, "w1").IsSuccess);
            Assert.AreEqual(DemoServer.AdReward, server.GemsOf(player));
        }

        [Test]
        public void StageClear_RewardOncePerClearId()
        {
            var server = NewServer();
            var player = SignIn(server, "demo-a");

            Assert.AreEqual(DemoServer.StageClearReward, Run(server.ClearStageAsync(player, "chapter01", "c1")).Value);
            Run(server.ClearStageAsync(player, "chapter01", "c1"));
            Assert.AreEqual(DemoServer.StageClearReward, server.GemsOf(player));
        }

        [Test]
        public void BadToken_Rejected()
        {
            var result = Run(NewServer().VerifyLoginAsync(new AuthVerifyRequest("fake", "demo-a", "fake-token|demo-b|1")));
            Assert.AreEqual("INVALID_TOKEN", result.Error.SdkCode);
        }
    }
}
