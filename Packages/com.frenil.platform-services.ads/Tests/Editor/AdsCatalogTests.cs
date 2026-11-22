using System.Collections.Generic;
using Frenil.PlatformServices.Ads.Fake;
using Frenil.PlatformServices.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.Tests
{
    /// <summary>설정 창이 쓰는 광고 카탈로그와 제공사 상태 판단. 이 저장소에는 광고 SDK가 없다.</summary>
    public sealed class AdsCatalogTests
    {
        private static ProviderDescriptor Find(string id)
        {
            foreach (var descriptor in ProviderCatalog.GetProviders("ads"))
            {
                if (descriptor.ProviderId == id) return descriptor;
            }

            return null;
        }

        private static HashSet<string> Loaded() => PackageState.LoadedAssemblyNames();

        [Test]
        public void Catalog_ListsRealAndFakeProviders()
        {
            foreach (var id in new[] { "admob", "unity-ads", "applovin", "fake", "fake-a", "fake-b" })
            {
                Assert.IsNotNull(Find(id), id);
            }
        }

        [Test]
        public void WithoutSdk_RealProvidersAreSdkMissing()
        {
            foreach (var id in new[] { "admob", "unity-ads", "applovin" })
            {
                var state = ProviderStatus.Evaluate(Find(id), Loaded(), null, null);
                Assert.AreEqual(ProviderState.SdkMissing, state, id);
                Assert.IsFalse(ProviderStatus.CanApply(state));
            }
        }

        [Test]
        public void Fake_NotInProfile_IsInstalled()
        {
            Assert.AreEqual(ProviderState.Installed, ProviderStatus.Evaluate(Find("fake"), Loaded(), null, null));
        }

        [Test]
        public void Fake_InProfileWithoutSettings_NeedsSetup()
        {
            var issues = new List<string>();
            var entries = new List<ProviderEntry> { new ProviderEntry("fake") };

            var state = ProviderStatus.Evaluate(Find("fake"), Loaded(), entries, issues);

            Assert.AreEqual(ProviderState.NeedsSetup, state);
            Assert.AreEqual(1, issues.Count);
        }

        [Test]
        public void Fake_InProfileWithSettings_IsApplied()
        {
            var settings = ScriptableObject.CreateInstance<FakeAdSettings>();
            try
            {
                var entries = new List<ProviderEntry> { new ProviderEntry("fake", settings) };
                Assert.AreEqual(ProviderState.Applied, ProviderStatus.Evaluate(Find("fake"), Loaded(), entries, null));
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Fake_SettingsTypeResolves()
        {
            Assert.AreEqual(typeof(FakeAdSettings), Find("fake").ResolveSettingsType());
        }
    }
}
