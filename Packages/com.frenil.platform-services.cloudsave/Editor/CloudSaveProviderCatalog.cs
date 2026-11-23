using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.CloudSave.Editor
{
    /// <summary>저장 제공사 카탈로그. 단일 제공사 카테고리다. Steam Cloud는 Steam 단계(M3)에서 추가한다.</summary>
    internal sealed class CloudSaveProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => CloudSaveCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = CloudSaveCategory.Id,
                ProviderId = "local-file",
                DisplayName = "기기 저장 (local-file)",
                Platforms = "전체 (Android, WebGL, Windows)",
                AssemblyName = "Frenil.PlatformServices.CloudSave.LocalFile",
                InstallKind = SdkInstallKind.None,
                ManualPath = "Documentation~/providers/local-file.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = CloudSaveCategory.Id,
                ProviderId = "fake",
                DisplayName = "가짜 클라우드 (fake)",
                Platforms = "전체 (에디터, 테스트)",
                AssemblyName = "Frenil.PlatformServices.CloudSave.Fake",
                InstallKind = SdkInstallKind.None,
                IsTestOnly = true,
            };
        }
    }
}
