using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Achievements.Editor
{
    /// <summary>업적 제공사 카탈로그. Android, WebGL은 제공사가 없다(미지원).</summary>
    internal sealed class AchievementsProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AchievementsCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AchievementsCategory.Id,
                ProviderId = "steam",
                DisplayName = "Steam 업적",
                Platforms = "Windows (Steam)",
                AssemblyName = "Frenil.PlatformServices.Achievements.Steam",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_STEAMWORKS",
                SdkPackageName = "com.rlabrecque.steamworks.net",
                SdkUpmInstallId = SteamworksInstall.UpmInstallId,
                SettingsTypeName = "Frenil.PlatformServices.Achievements.Steam.SteamAchievementsSettings, Frenil.PlatformServices.Achievements.Steam",
                ManualPath = "Documentation~/providers/steam.md",
            };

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
