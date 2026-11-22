using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Ads.Editor
{
    /// <summary>
    /// 광고 제공사 카탈로그. SDK를 참조하지 않아 항상 컴파일되고, SDK가 없는 제공사도 설정 창에 보여 준다.
    /// SDK 패키지 이름, 설치 ID, 감지 타입 이름은 M0/M4에서 확인한다 (SPEC 3.1).
    /// </summary>
    internal sealed class AdsProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AdsCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AdsCategory.Id,
                ProviderId = "admob",
                DisplayName = "AdMob",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Ads.AdMob",
                InstallKind = SdkInstallKind.PackageOrAssets,
                SdkSymbol = "PS_SDK_ADMOB",
                SdkPackageName = "com.google.ads.mobile",
                SdkProbeTypeName = "GoogleMobileAds.Api.MobileAds, GoogleMobileAds",
                SettingsTypeName = "Frenil.PlatformServices.Ads.AdMob.AdMobSettings, Frenil.PlatformServices.Ads.AdMob",
                ManualPath = "Documentation~/providers/admob.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AdsCategory.Id,
                ProviderId = "unity-ads",
                DisplayName = "Unity Ads",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Ads.UnityAds",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_UNITYADS",
                SdkPackageName = "com.unity.ads",
                SdkUpmInstallId = "com.unity.ads",
                SettingsTypeName = "Frenil.PlatformServices.Ads.UnityAds.UnityAdsSettings, Frenil.PlatformServices.Ads.UnityAds",
                ManualPath = "Documentation~/providers/unity-ads.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AdsCategory.Id,
                ProviderId = "applovin",
                DisplayName = "AppLovin MAX",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Ads.AppLovin",
                InstallKind = SdkInstallKind.PackageOrAssets,
                SdkSymbol = "PS_SDK_APPLOVIN",
                SdkPackageName = "com.applovin.mediation.ads",
                SdkProbeTypeName = "MaxSdk, MaxSdk.Scripts",
                SettingsTypeName = "Frenil.PlatformServices.Ads.AppLovin.AppLovinSettings, Frenil.PlatformServices.Ads.AppLovin",
                ManualPath = "Documentation~/providers/applovin.md",
            };

            foreach (var id in new[] { "fake", "fake-a", "fake-b" })
            {
                yield return new ProviderDescriptor
                {
                    CategoryId = AdsCategory.Id,
                    ProviderId = id,
                    DisplayName = $"가짜 광고 ({id})",
                    Platforms = "전체 (에디터, 테스트)",
                    AssemblyName = "Frenil.PlatformServices.Ads.Fake",
                    InstallKind = SdkInstallKind.None,
                    SettingsTypeName = "Frenil.PlatformServices.Ads.Fake.FakeAdSettings, Frenil.PlatformServices.Ads.Fake",
                    IsTestOnly = true,
                };
            }
        }
    }
}
