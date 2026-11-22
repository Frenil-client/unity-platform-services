using System.Collections.Generic;
using NUnit.Framework;

namespace Frenil.PlatformServices.Ads.Tests
{
    public sealed class AdPriorityTests
    {
        [Test]
        public void PicksFirstReady()
        {
            Assert.AreEqual(1, AdPriority.PickNext(new[] { false, true, true }, new HashSet<int>()));
        }

        [Test]
        public void SkipsTried()
        {
            Assert.AreEqual(2, AdPriority.PickNext(new[] { true, true, true }, new HashSet<int> { 0, 1 }));
        }

        [Test]
        public void NoneReady_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, AdPriority.PickNext(new[] { false, false }, null));
            Assert.AreEqual(-1, AdPriority.PickNext(new bool[0], null));
        }

        [Test]
        public void AllReadyTried_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, AdPriority.PickNext(new[] { true, false }, new HashSet<int> { 0 }));
        }

        [Test]
        public void WatchId_IncludesProviderTokenAndNonce()
        {
            Assert.AreEqual("admob:abc:n1", AdWatchId.Create("admob", "abc", "n1"));
        }

        [Test]
        public void WatchId_MissingToken_UsesDash()
        {
            Assert.AreEqual("admob:-:n1", AdWatchId.Create("admob", null, "n1"));
        }

        [Test]
        public void WatchId_SameTokenDifferentNonce_Differs()
        {
            // AdMob 에디터 대체 광고처럼 SDK 값이 매번 같아도 시청 ID는 달라야 한다.
            Assert.AreNotEqual(AdWatchId.Create("admob", "Placeholder", "a"), AdWatchId.Create("admob", "Placeholder", "b"));
        }
    }
}
