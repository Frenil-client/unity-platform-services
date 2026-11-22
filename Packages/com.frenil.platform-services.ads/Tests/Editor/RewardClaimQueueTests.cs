using System;
using NUnit.Framework;

namespace Frenil.PlatformServices.Ads.Tests
{
    public sealed class RewardClaimQueueTests
    {
        private static readonly long T0 = new DateTime(2026, 11, 22, 0, 0, 0, DateTimeKind.Utc).Ticks;

        private static RewardClaim Claim(string id) => new RewardClaim(id, "reward_daily", "admob", "p1", T0);

        private static long Seconds(double s) => TimeSpan.FromSeconds(s).Ticks;

        [Test]
        public void Add_SameWatchIdTwice_KeepsOne()
        {
            var queue = new RewardClaimQueue();

            Assert.IsTrue(queue.Add(Claim("w1")));
            Assert.IsFalse(queue.Add(Claim("w1")));
            Assert.AreEqual(1, queue.Items.Count);
        }

        [Test]
        public void Retriable_BacksOffThenAwaitsUser()
        {
            var queue = new RewardClaimQueue(new RewardClaimPolicy(maxAutoAttempts: 3, initialBackoffSeconds: 2, backoffMultiplier: 2));
            queue.Add(Claim("w1"));

            Assert.AreEqual(ClaimState.Retrying, queue.MarkFailed("w1", ClaimFailure.Retriable, T0));
            Assert.AreEqual(T0 + Seconds(2), queue.Find("w1").NextAttemptTicks);
            Assert.IsNull(queue.NextDue(T0 + Seconds(1)), "backoff 중에는 보내지 않는다");
            Assert.IsNotNull(queue.NextDue(T0 + Seconds(2)));

            Assert.AreEqual(ClaimState.Retrying, queue.MarkFailed("w1", ClaimFailure.Retriable, T0));
            Assert.AreEqual(T0 + Seconds(4), queue.Find("w1").NextAttemptTicks);

            Assert.AreEqual(ClaimState.AwaitingUser, queue.MarkFailed("w1", ClaimFailure.Retriable, T0));
            Assert.IsNull(queue.NextDue(long.MaxValue), "자동 재시도를 다 쓰면 보내지 않는다");
            Assert.AreEqual(1, queue.Items.Count, "지급 확인 전에는 지우지 않는다");
        }

        [Test]
        public void ResumeAll_ResetsAttempts()
        {
            var queue = new RewardClaimQueue(new RewardClaimPolicy(maxAutoAttempts: 1));
            queue.Add(Claim("w1"));
            queue.MarkFailed("w1", ClaimFailure.Retriable, T0);

            queue.ResumeAll(T0 + Seconds(10));

            var item = queue.NextDue(T0 + Seconds(10));
            Assert.IsNotNull(item);
            Assert.AreEqual(0, item.Attempts);
            Assert.IsFalse(item.AwaitingUser);
        }

        [Test]
        public void Rejected_IsRemoved()
        {
            var queue = new RewardClaimQueue();
            queue.Add(Claim("w1"));

            Assert.AreEqual(ClaimState.Removed, queue.MarkFailed("w1", ClaimFailure.Rejected, T0));
            Assert.AreEqual(0, queue.Items.Count);
        }

        [Test]
        public void Backoff_IsCapped()
        {
            var policy = new RewardClaimPolicy(initialBackoffSeconds: 2, backoffMultiplier: 10, maxBackoffSeconds: 30);

            Assert.AreEqual(2, policy.BackoffSeconds(1));
            Assert.AreEqual(20, policy.BackoffSeconds(2));
            Assert.AreEqual(30, policy.BackoffSeconds(3));
        }

        [Test]
        public void Serialize_RoundTrip()
        {
            var queue = new RewardClaimQueue(new RewardClaimPolicy(maxAutoAttempts: 2));
            queue.Add(Claim("admob:resp:n1"));
            queue.Add(Claim("fake-a:-:n2"));
            queue.MarkFailed("admob:resp:n1", ClaimFailure.Retriable, T0);
            queue.MarkFailed("admob:resp:n1", ClaimFailure.Retriable, T0);

            var restored = RewardClaimQueue.Deserialize(queue.Serialize());

            Assert.AreEqual(2, restored.Items.Count);
            var first = restored.Find("admob:resp:n1");
            Assert.AreEqual("reward_daily", first.Placement);
            Assert.AreEqual("admob", first.ProviderId);
            Assert.AreEqual("p1", first.PlayerId);
            Assert.AreEqual(2, first.Attempts);
            Assert.IsTrue(first.AwaitingUser);
            Assert.IsFalse(restored.Find("fake-a:-:n2").AwaitingUser);
        }

        [Test]
        public void Deserialize_BadInput_GivesEmptyOrSkipsLines()
        {
            Assert.AreEqual(0, RewardClaimQueue.Deserialize(null).Items.Count);
            Assert.AreEqual(0, RewardClaimQueue.Deserialize("garbage").Items.Count);

            var text = "reward-claims v1\nbroken line\nw1\tp\tadmob\tp1\t1\t0\t1\t0\n";
            var queue = RewardClaimQueue.Deserialize(text);
            Assert.AreEqual(1, queue.Items.Count);
            Assert.AreEqual("w1", queue.Items[0].WatchId);
        }
    }
}
