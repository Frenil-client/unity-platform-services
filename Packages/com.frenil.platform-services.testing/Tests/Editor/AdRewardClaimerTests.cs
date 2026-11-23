using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Testing.Ads;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Tests
{
    /// <summary>
    /// 광고 보상 지급 엣지케이스 (SPEC 6.3, 8장). 가짜 서버와 즉시 지연으로 재시도와 시간 초과를 바로 재현한다.
    /// </summary>
    public sealed class AdRewardClaimerTests
    {
        private static readonly DateTime Now = new DateTime(2026, 11, 22, 0, 0, 0, DateTimeKind.Utc);

        private FakeAdRewardBackend _server;
        private MemoryRewardClaimStore _store;

        [SetUp]
        public void SetUp()
        {
            _server = new FakeAdRewardBackend { Delay = AwaitableUtil.ImmediateDelay };
            _store = new MemoryRewardClaimStore();
        }

        private AdRewardClaimer Claimer()
        {
            return new AdRewardClaimer(_server, _store, new RewardClaimPolicy(maxAutoAttempts: 3), 10f, () => Now,
                AwaitableUtil.ImmediateDelay);
        }

        private static int s_watch;

        private static AdShowResult Shown(AdShowOutcome outcome = AdShowOutcome.Completed)
        {
            s_watch++;
            return new AdShowResult("reward_daily", "fake-a", outcome, $"fake-a:-:{s_watch}", new List<string> { "fake-a" });
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        [Test]
        public void Completed_IsGrantedOnce_AndRemovedFromQueue()
        {
            var claimer = Claimer();

            var result = Run(claimer.ClaimAsync(Shown(), "p1"));

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsFalse(result.Value.AlreadyGranted);
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, claimer.Pending.Count);
        }

        [Test]
        public void Closed_IsNotSent()
        {
            var result = Run(Claimer().ClaimAsync(Shown(AdShowOutcome.Closed), "p1"));

            Assert.AreEqual(ErrorKind.Cancelled, result.Error.Kind);
            Assert.AreEqual(0, _server.RequestCount);
        }

        [Test]
        public void NoPlayerId_IsNotReady()
        {
            var result = Run(Claimer().ClaimAsync(Shown(), null));

            Assert.AreEqual(ErrorKind.NotReady, result.Error.Kind);
            Assert.AreEqual(0, _server.RequestCount);
        }

        [Test]
        public void ResponseLost_RetryGetsAlreadyGranted_GrantedOnlyOnce()
        {
            _server.LoseResponseCount = 1;
            var claimer = Claimer();

            var result = Run(claimer.ClaimAsync(Shown(), "p1"));

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsTrue(result.Value.AlreadyGranted, "첫 요청에서 이미 지급됐고 응답만 유실됐다");
            Assert.AreEqual(2, _server.RequestCount);
            Assert.AreEqual(1, _server.GrantCount, "중복 지급 없음");
            Assert.AreEqual(0, claimer.Pending.Count);
        }

        [Test]
        public void ServerUnreachableTwice_ThirdAttemptSucceeds()
        {
            _server.FailBeforeProcessCount = 2;

            var result = Run(Claimer().ClaimAsync(Shown(), "p1"));

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(3, _server.RequestCount);
            Assert.AreEqual(1, _server.GrantCount);
        }

        [Test]
        public void RetriesExhausted_IsPending_ThenProcessPendingGrants()
        {
            _server.FailBeforeProcessCount = 3;
            var claimer = Claimer();
            AdRewardGrant later = null;
            claimer.Granted += grant => later = grant;

            var result = Run(claimer.ClaimAsync(Shown(), "p1"));

            Assert.AreEqual(ErrorKind.Pending, result.Error.Kind);
            Assert.AreEqual(1, claimer.Pending.Count, "지급 확인 전에는 대기열에 남는다");
            Assert.IsTrue(claimer.Pending[0].AwaitingUser);

            var granted = Run(claimer.ProcessPendingAsync());

            Assert.AreEqual(1, granted);
            Assert.IsNotNull(later);
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, claimer.Pending.Count);
        }

        [Test]
        public void Rejected_IsRemovedAndNotRetried()
        {
            _server.DailyLimitPerPlayer = 1;
            var claimer = Claimer();
            Assert.IsTrue(Run(claimer.ClaimAsync(Shown(), "p1")).IsSuccess);

            var second = Run(claimer.ClaimAsync(Shown(), "p1"));

            Assert.AreEqual(ErrorKind.Backend, second.Error.Kind);
            Assert.AreEqual("DAILY_LIMIT", second.Error.SdkCode);
            Assert.AreEqual(2, _server.RequestCount, "거절은 다시 보내지 않는다");
            Assert.AreEqual(0, claimer.Pending.Count);
        }

        [Test]
        public void AppRestart_PendingClaimIsSentByNewClaimer()
        {
            _server.FailBeforeProcessCount = 3;
            var before = Claimer();
            var shown = Shown();
            Assert.AreEqual(ErrorKind.Pending, Run(before.ClaimAsync(shown, "p1")).Error.Kind);

            // 앱이 꺼졌다가 다시 켜졌다. 서버는 그대로, 클라이언트는 저장소에서 다시 읽는다.
            var after = Claimer();
            Assert.AreEqual(1, after.Pending.Count, "디스크 대기열에서 복원");
            Assert.AreEqual(shown.WatchId, after.Pending[0].WatchId);

            Assert.AreEqual(1, Run(after.ProcessPendingAsync()));
            Assert.IsTrue(_server.IsGranted(shown.WatchId));
            Assert.AreEqual(0, after.Pending.Count);
        }

        [Test]
        public void ConfigureRewards_SignIn_SendsPendingWithoutGameCode()
        {
            var player = PlatformServices.Player;
            player.SetPlayerId(null);
            try
            {
                _server.FailBeforeProcessCount = 3;
                var shown = Shown();
                Assert.AreEqual(ErrorKind.Pending, Run(Claimer().ClaimAsync(shown, "p1")).Error.Kind);

                // 앱 재시작: 연결만 하고 ProcessPendingAsync는 부르지 않는다. 로그인이 대기 보상을 보낸다.
                var rewards = PlatformAds.ConfigureRewards(_server, _store);
                var granted = new List<AdRewardGrant>();
                rewards.Granted += granted.Add;
                Assert.AreEqual(0, _server.GrantCount, "로그인 전에는 보내지 않는다");

                player.SetPlayerId("p1");

                Assert.AreEqual(1, granted.Count);
                Assert.IsTrue(_server.IsGranted(shown.WatchId));
                Assert.AreEqual(0, rewards.Pending.Count);
            }
            finally
            {
                PlatformAds.ConfigureRewards(_server, new MemoryRewardClaimStore(), autoProcessPending: false);
                player.SetPlayerId(null);
            }
        }

        [Test]
        public void ConfigureRewards_AutoOff_SignInSendsNothing()
        {
            var player = PlatformServices.Player;
            player.SetPlayerId(null);
            try
            {
                _server.FailBeforeProcessCount = 3;
                Run(Claimer().ClaimAsync(Shown(), "p1"));

                var rewards = PlatformAds.ConfigureRewards(_server, _store, autoProcessPending: false);
                player.SetPlayerId("p1");

                Assert.AreEqual(1, rewards.Pending.Count);
                Assert.AreEqual(0, _server.GrantCount);
            }
            finally
            {
                player.SetPlayerId(null);
            }
        }

        [Test]
        public void GrantedButResponseLost_AppRestart_GrantedOnlyOnce()
        {
            // 두 번은 서버에 닿지 않고, 세 번째는 지급됐지만 응답이 유실된 채 자동 재시도를 다 쓰고 앱이 꺼진 경우.
            _server.LoseResponseCount = 1;
            _server.FailBeforeProcessCount = 2;
            var shown = Shown();
            Assert.AreEqual(ErrorKind.Pending, Run(Claimer().ClaimAsync(shown, "p1")).Error.Kind);
            Assert.AreEqual(1, _server.GrantCount, "서버는 이미 지급했다");

            var after = Claimer();
            Assert.AreEqual(1, Run(after.ProcessPendingAsync()));

            Assert.AreEqual(1, _server.GrantCount, "다음 실행의 재요청도 중복 지급하지 않는다");
            Assert.AreEqual(0, after.Pending.Count);
        }

        [Test]
        public void SameShowClaimedTwice_IsGrantedOnce()
        {
            var claimer = Claimer();
            var shown = Shown();

            Assert.IsTrue(Run(claimer.ClaimAsync(shown, "p1")).IsSuccess);
            var again = Run(claimer.ClaimAsync(shown, "p1"));

            Assert.IsTrue(again.IsSuccess);
            Assert.IsTrue(again.Value.AlreadyGranted);
            Assert.AreEqual(1, _server.GrantCount);
        }

        [Test]
        public void CorruptStore_StartsEmpty()
        {
            _store.Data = "not a queue";

            Assert.AreEqual(0, Claimer().Pending.Count);
        }

        [Test]
        public void ClaimIsSavedBeforeSending()
        {
            // 서버가 끝내 응답하지 않아도(시간 제한도 아직 안 지남) 요청은 이미 저장돼 있다.
            var claimer = new AdRewardClaimer(new NeverRespondingBackend(), _store, null, 10f, () => Now,
                _ => new AwaitableCompletionSource().Awaitable);

            _ = claimer.ClaimAsync(Shown(), "p1");

            StringAssert.Contains("fake-a:-:", _store.Data);
        }

        private sealed class NeverRespondingBackend : IAdRewardBackend
        {
            public Awaitable<Result<AdRewardGrant>> GrantAsync(AdRewardClaim claim) => AwaitableUtil.Never<Result<AdRewardGrant>>();
        }
    }
}
