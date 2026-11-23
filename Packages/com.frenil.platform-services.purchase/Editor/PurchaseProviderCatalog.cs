using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Purchase.Editor
{
    /// <summary>
    /// 결제 제공사 카탈로그. 결제는 플랫폼마다 스토어가 하나라 설정 창에서 하나만 적용할 수 있다.
    /// Steam 결제 흉내는 만들지 않는다(2026-11-24 결정).
    /// </summary>
    internal sealed class PurchaseProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => PurchaseCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = PurchaseCategory.Id,
                ProviderId = "unity-iap",
                DisplayName = "Unity IAP",
                Platforms = "Android (에디터는 IAP 가짜 스토어)",
                AssemblyName = "Frenil.PlatformServices.Purchase.UnityIap",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_UNITY_IAP",
                SdkPackageName = "com.unity.purchasing",
                SdkUpmInstallId = "com.unity.purchasing@5.5.1",
                SettingsTypeName = "Frenil.PlatformServices.Purchase.UnityIap.UnityIapSettings, Frenil.PlatformServices.Purchase.UnityIap",
                ManualPath = "Documentation~/providers/unity-iap.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = PurchaseCategory.Id,
                ProviderId = "web-sim",
                DisplayName = "웹 결제 흉내 (web-sim)",
                Platforms = "WebGL, 에디터 (결제 페이지와 결제사는 흉내, 실결제 없음)",
                AssemblyName = "Frenil.PlatformServices.Purchase.WebSim",
                InstallKind = SdkInstallKind.None,
                ManualPath = "Documentation~/providers/web-sim.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = PurchaseCategory.Id,
                ProviderId = "fake",
                DisplayName = "가짜 스토어 (fake)",
                Platforms = "전체 (에디터, 테스트)",
                AssemblyName = "Frenil.PlatformServices.Purchase.Fake",
                InstallKind = SdkInstallKind.None,
                IsTestOnly = true,
            };
        }
    }
}
