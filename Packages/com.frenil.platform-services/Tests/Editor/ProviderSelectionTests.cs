using System.Collections.Generic;
using NUnit.Framework;

namespace Frenil.PlatformServices.Tests
{
    public sealed class ProviderSelectionTests
    {
        private static readonly HashSet<string> s_compiled = new HashSet<string> { "admob", "applovin", "unity-ads" };

        private static ProviderSelectionResult Resolve(CompositionMode mode, params string[] requested)
        {
            return ProviderSelection.Resolve("ads", requested, s_compiled.Contains, mode);
        }

        [Test]
        public void Priority_KeepsProfileOrder()
        {
            var result = Resolve(CompositionMode.Priority, "applovin", "admob", "unity-ads");

            CollectionAssert.AreEqual(new[] { "applovin", "admob", "unity-ads" }, result.Selected);
            Assert.IsEmpty(result.Warnings);
        }

        [Test]
        public void NotCompiledProvider_IsSkippedWithWarning()
        {
            var result = Resolve(CompositionMode.Priority, "ironsource", "admob");

            CollectionAssert.AreEqual(new[] { "admob" }, result.Selected);
            Assert.AreEqual(1, result.Warnings.Count);
            StringAssert.Contains("ironsource", result.Warnings[0]);
        }

        [Test]
        public void Duplicate_IsUsedOnce()
        {
            var result = Resolve(CompositionMode.Broadcast, "admob", "admob");

            CollectionAssert.AreEqual(new[] { "admob" }, result.Selected);
            Assert.AreEqual(1, result.Warnings.Count);
        }

        [Test]
        public void Single_KeepsFirstOnly()
        {
            var result = Resolve(CompositionMode.Single, "admob", "applovin", "unity-ads");

            CollectionAssert.AreEqual(new[] { "admob" }, result.Selected);
            Assert.AreEqual(2, result.Warnings.Count);
        }

        [Test]
        public void Single_FirstNotCompiled_UsesNextCompiled()
        {
            var result = Resolve(CompositionMode.Single, "ironsource", "applovin");

            CollectionAssert.AreEqual(new[] { "applovin" }, result.Selected);
        }

        [Test]
        public void NullOrEmpty_GivesNothing()
        {
            Assert.IsEmpty(ProviderSelection.Resolve("ads", null, s_compiled.Contains, CompositionMode.Priority).Selected);
            Assert.IsEmpty(Resolve(CompositionMode.Priority).Selected);
        }

        [Test]
        public void BlankId_IsSkipped()
        {
            var result = Resolve(CompositionMode.Priority, "", "admob");

            CollectionAssert.AreEqual(new[] { "admob" }, result.Selected);
            Assert.AreEqual(1, result.Warnings.Count);
        }
    }
}
