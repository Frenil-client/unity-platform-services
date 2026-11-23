using System;
using NUnit.Framework;

namespace Frenil.PlatformServices.Purchase.Tests
{
    public sealed class PurchaseGrantQueueTests
    {
        private static readonly long T0 = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc).Ticks;

        private static PendingPurchase Purchase(string tx, string receipt = "{}")
        {
            return new PendingPurchase(tx, "gem_100", "fake", "p1", "order-1", receipt, T0);
        }

        [Test]
        public void Add_SameTransactionTwice_KeepsOne()
        {
            var queue = new PurchaseGrantQueue();

            Assert.IsTrue(queue.Add(Purchase("t1")));
            Assert.IsFalse(queue.Add(Purchase("t1")));
            Assert.AreEqual(1, queue.Items.Count);
        }

        [Test]
        public void MarkGranted_KeepsUntilRemoved()
        {
            var queue = new PurchaseGrantQueue();
            queue.Add(Purchase("t1"));

            queue.MarkGranted("t1");

            Assert.IsTrue(queue.Find("t1").Granted, "구매 확정 전까지 남는다");
            Assert.IsTrue(queue.Remove("t1"));
            Assert.AreEqual(0, queue.Items.Count);
        }

        [Test]
        public void Retriable_ThenAwaitingUser_ThenResume()
        {
            var queue = new PurchaseGrantQueue(new GrantRetryPolicy(maxAutoAttempts: 3, initialBackoffSeconds: 2));
            queue.Add(Purchase("t1"));

            Assert.AreEqual(GrantState.Retrying, queue.MarkFailed("t1", GrantFailure.Retriable, T0));
            Assert.AreEqual(T0 + TimeSpan.FromSeconds(2).Ticks, queue.Find("t1").NextAttemptTicks);
            Assert.AreEqual(GrantState.Retrying, queue.MarkFailed("t1", GrantFailure.Retriable, T0));
            Assert.AreEqual(GrantState.AwaitingUser, queue.MarkFailed("t1", GrantFailure.Retriable, T0));
            Assert.IsTrue(queue.Find("t1").AwaitingUser);

            queue.ResumeAll(T0);
            Assert.AreEqual(0, queue.Find("t1").Attempts);
            Assert.IsFalse(queue.Find("t1").AwaitingUser);
        }

        [Test]
        public void Rejected_IsRemoved()
        {
            var queue = new PurchaseGrantQueue();
            queue.Add(Purchase("t1"));

            Assert.AreEqual(GrantState.Removed, queue.MarkFailed("t1", GrantFailure.Rejected, T0));
            Assert.AreEqual(0, queue.Items.Count);
        }

        [Test]
        public void Serialize_RoundTrip_KeepsReceiptWithTabsAndNewlines()
        {
            var receipt = "{\n\t\"payload\": \"한글 영수증\\t탭\",\n\t\"signature\": \"abc==\"\n}";
            var queue = new PurchaseGrantQueue();
            queue.Add(Purchase("t1", receipt));
            queue.Add(Purchase("t2"));
            queue.MarkGranted("t2");
            queue.MarkFailed("t1", GrantFailure.Retriable, T0);

            var restored = PurchaseGrantQueue.Deserialize(queue.Serialize());

            Assert.AreEqual(2, restored.Items.Count);
            Assert.AreEqual(receipt, restored.Find("t1").Receipt);
            Assert.AreEqual("order-1", restored.Find("t1").OrderId);
            Assert.AreEqual(1, restored.Find("t1").Attempts);
            Assert.IsTrue(restored.Find("t2").Granted);
        }

        [Test]
        public void Deserialize_BadInput()
        {
            Assert.AreEqual(0, PurchaseGrantQueue.Deserialize(null).Items.Count);
            Assert.AreEqual(0, PurchaseGrantQueue.Deserialize("garbage").Items.Count);
            Assert.AreEqual(0, PurchaseGrantQueue.Deserialize("pending-purchases v1\nnot\tbase64\n").Items.Count);
        }
    }
}
