using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Achievements.Editor
{
    /// <summary>업적 제공사 카탈로그. Steam은 Steam 단계(M3)에서 추가한다. Android, WebGL은 제공사가 없다(미지원).</summary>
    internal sealed class AchievementsProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AchievementsCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AchievementsCategory.Id,
                ProviderId = "fake",
                DisplayName = "가짜 업적 플랫폼 (fake)",
                Platforms = "전체 (에디터, 테스트)",
                AssemblyName = "Frenil.PlatformServices.Achievements.Fake",
                InstallKind = SdkInstallKind.None,
                IsTestOnly = true,
            };
        }
    }
}
