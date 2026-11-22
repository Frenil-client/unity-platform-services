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
            foreach (var id in new[] { "admob", "yandex", "fake", "fake-a", "fake-b" })
            {
                Assert.IsNotNull(Find(id), id);
            }
        }

        [Test]
        public void Yandex_InstalledByUpm_IsCompiled()
        {
            // Yandex는 UPM 패키지(com.yandex.mobileads)라 versionDefines가 심볼을 자동으로 잡는다.
            var state = ProviderStatus.Evaluate(Find("yandex"), Loaded(), null, null);

            Assert.AreEqual(ProviderState.Installed, state);
            Assert.IsTrue(Loaded().Contains("Frenil.PlatformServices.Ads.Yandex"));
        }

        [Test]
        public void Catalog_DoesNotListRemovedProviders()
        {
            // Unity Ads(직접 연동 지원 종료), AppLovin MAX(신규 퍼블리셔 가입 중단)는 뺐다 (SPEC 14장).
            Assert.IsNull(Find("unity-ads"));
            Assert.IsNull(Find("applovin"));
        }

        [Test]
        public void ProviderWithoutSdk_IsSdkMissing()
        {
            // SDK가 없어 어셈블리가 컴파일되지 않은 제공사. 실제 제공사 대신 가상의 제공사로 상태 판단만 확인한다.
            var descriptor = new ProviderDescriptor
            {
                CategoryId = "ads",
                ProviderId = "not-installed",
                AssemblyName = "Frenil.PlatformServices.Ads.NotInstalled",
                InstallKind = SdkInstallKind.Package,
            };

            var state = ProviderStatus.Evaluate(descriptor, Loaded(), null, null);

            Assert.AreEqual(ProviderState.SdkMissing, state);
            Assert.IsFalse(ProviderStatus.CanApply(state));
        }

        [Test]
        public void AdMob_SdkInAssets_IsSymbolMissingOrInstalled()
        {
            // AdMob SDK는 .unitypackage로 Assets/에 있다. 심볼이 없으면 "심볼 필요", 있으면 컴파일돼 "설치됨".
            var descriptor = Find("admob");
            Assert.IsTrue(descriptor.IsSdkTypePresent(), "GoogleMobileAds.Api.MobileAds 타입을 찾지 못함");

            var state = ProviderStatus.Evaluate(descriptor, Loaded(), null, null);
            var compiled = Loaded().Contains("Frenil.PlatformServices.Ads.AdMob");
            Assert.AreEqual(compiled ? ProviderState.Installed : ProviderState.SymbolMissing, state);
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
