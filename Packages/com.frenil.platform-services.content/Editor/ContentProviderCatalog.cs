using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Content.Editor
{
    /// <summary>리소스 제공사 카탈로그. Addressables는 UPM 패키지(com.unity.addressables)가 있을 때만 컴파일된다.</summary>
    internal sealed class ContentProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => ContentCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = ContentCategory.Id,
                ProviderId = "addressables",
                DisplayName = "Addressables",
                Platforms = "전체 (Android, Windows, WebGL)",
                AssemblyName = "Frenil.PlatformServices.Content.Addressables",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_ADDRESSABLES",
                SdkPackageName = "com.unity.addressables",
                SdkUpmInstallId = "com.unity.addressables@2.8.1",
                ManualPath = "Documentation~/providers/addressables.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = ContentCategory.Id,
                ProviderId = "fake",
                DisplayName = "가짜 리소스 (fake, 기본은 실제 Addressables 통과)",
                Platforms = "전체 (에디터, 테스트)",
                AssemblyName = "Frenil.PlatformServices.Content.Fake",
                InstallKind = SdkInstallKind.None,
                IsTestOnly = true,
            };
        }
    }
}