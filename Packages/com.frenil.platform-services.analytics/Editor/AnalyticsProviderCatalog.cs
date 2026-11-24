using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Analytics.Editor
{
    /// <summary>
    /// 분석 제공사 카탈로그. 여러 제공사로 동시에 보내므로 설정 창에서 여러 개를 적용할 수 있다.
    /// Adjust는 계정을 받으면 추가한다.
    /// </summary>
    internal sealed class AnalyticsProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AnalyticsCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AnalyticsCategory.Id,
                ProviderId = "firebase-web",
                DisplayName = "Firebase Analytics 웹 (GA4)",
                Platforms = "WebGL",
                AssemblyName = "Frenil.PlatformServices.Analytics.FirebaseWeb",
                InstallKind = SdkInstallKind.None,
                ManualPath = "Documentation~/providers/firebase-web.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AnalyticsCategory.Id,
                ProviderId = "firebase",
                DisplayName = "Firebase Analytics",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Analytics.Firebase",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_FIREBASE_ANALYTICS",
                SdkPackageName = "com.google.firebase.analytics",
                ManualPath = "Documentation~/providers/firebase.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AnalyticsCategory.Id,
                ProviderId = "local-log",
                DisplayName = "로컬 파일 기록 (local-log)",
                Platforms = "전체 (분석 SDK가 없는 Windows/Steam용)",
                AssemblyName = "Frenil.PlatformServices.Analytics.LocalLog",
                InstallKind = SdkInstallKind.None,
                SettingsTypeName = "Frenil.PlatformServices.Analytics.LocalLog.LocalLogAnalyticsSettings, Frenil.PlatformServices.Analytics.LocalLog",
                ManualPath = "Documentation~/providers/local-log.md",
            };

            yield return Fake("fake", "가짜 분석 (fake)");
            yield return Fake("fake-b", "가짜 분석 B (fake-b, 하나만 실패시키기)");
        }

        private static ProviderDescriptor Fake(string id, string name) => new ProviderDescriptor
        {
            CategoryId = AnalyticsCategory.Id,
            ProviderId = id,
            DisplayName = name,
            Platforms = "전체 (에디터, 테스트)",
            AssemblyName = "Frenil.PlatformServices.Analytics.Fake",
            InstallKind = SdkInstallKind.None,
            IsTestOnly = true,
        };
    }
}
