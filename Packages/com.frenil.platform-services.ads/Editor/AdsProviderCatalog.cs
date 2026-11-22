using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Ads.Editor
{
    /// <summary>
    /// 광고 제공사 카탈로그. SDK를 참조하지 않아 항상 컴파일되고, SDK가 없는 제공사도 설정 창에 보여 준다.
    /// SDK 패키지 이름, 설치 ID, 감지 타입 이름은 M0/M4에서 확인한다 (SPEC 3.1).
    /// Unity Ads(직접 연동 지원 종료)와 AppLovin MAX(신규 퍼블리셔 가입 중단)는 제공사에서 뺐다 (SPEC 14장).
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
                ProviderId = "yandex",
                DisplayName = "Yandex Mobile Ads",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Ads.Yandex",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_YANDEX",
                SdkPackageName = "com.yandex.mobileads",
                SettingsTypeName = "Frenil.PlatformServices.Ads.Yandex.YandexAdsSettings, Frenil.PlatformServices.Ads.Yandex",
                ManualPath = "Documentation~/providers/yandex.md",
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
