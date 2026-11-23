using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Auth.Editor
{
    /// <summary>
    /// 계정 제공사 카탈로그. 플랫폼 계정에 묶이므로 설정 창에서 하나만 적용할 수 있다.
    /// Firebase, Steam은 해당 단계에서 추가한다.
    /// </summary>
    internal sealed class AuthProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AuthCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AuthCategory.Id,
                ProviderId = "fake",
                DisplayName = "가짜 계정 (fake)",
                Platforms = "전체 (에디터, 테스트)",
                AssemblyName = "Frenil.PlatformServices.Auth.Fake",
                InstallKind = SdkInstallKind.None,
                IsTestOnly = true,
            };
        }
    }
}
