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
        public void WatchId_IncludesProvider()
        {
            Assert.AreEqual("admob:abc", AdWatchId.Create("admob", "abc"));
        }
    }
}
