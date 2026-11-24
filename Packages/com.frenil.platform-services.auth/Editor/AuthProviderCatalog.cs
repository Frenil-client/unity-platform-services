using System.Collections.Generic;
using Frenil.PlatformServices.Editor;

namespace Frenil.PlatformServices.Auth.Editor
{
    /// <summary>
    /// 계정 제공사 카탈로그. 플랫폼 계정에 묶이므로 설정 창에서 하나만 적용할 수 있다.
    /// </summary>
    internal sealed class AuthProviderCatalog : IProviderCatalogSource
    {
        public string CategoryId => AuthCategory.Id;

        public IEnumerable<ProviderDescriptor> GetProviders()
        {
            yield return new ProviderDescriptor
            {
                CategoryId = AuthCategory.Id,
                ProviderId = "firebase-web",
                DisplayName = "Firebase 계정 웹 (익명 로그인)",
                Platforms = "WebGL",
                AssemblyName = "Frenil.PlatformServices.Auth.FirebaseWeb",
                InstallKind = SdkInstallKind.None,
                ManualPath = "Documentation~/providers/firebase-web.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AuthCategory.Id,
                ProviderId = "firebase",
                DisplayName = "Firebase 계정 (익명 로그인)",
                Platforms = "Android",
                AssemblyName = "Frenil.PlatformServices.Auth.Firebase",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_FIREBASE_AUTH",
                SdkPackageName = "com.google.firebase.auth",
                ManualPath = "Documentation~/providers/firebase.md",
            };

            yield return new ProviderDescriptor
            {
                CategoryId = AuthCategory.Id,
                ProviderId = "steam",
                DisplayName = "Steam 계정",
                Platforms = "Windows (Steam)",
                AssemblyName = "Frenil.PlatformServices.Auth.Steam",
                InstallKind = SdkInstallKind.Package,
                SdkSymbol = "PS_SDK_STEAMWORKS",
                SdkPackageName = "com.rlabrecque.steamworks.net",
                SdkUpmInstallId = SteamworksInstall.UpmInstallId,
                SettingsTypeName = "Frenil.PlatformServices.Vendors.Steamworks.SteamworksSettings, Frenil.PlatformServices.Vendors.Steamworks",
                ManualPath = "Documentation~/providers/steam.md",
            };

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
