namespace Frenil.PlatformServices.Editor
{
    /// <summary>Steam 제공사(계정, 업적, Steam Cloud)가 함께 쓰는 Steamworks.NET 설치 값.</summary>
    public static class SteamworksInstall
    {
        /// <summary>검증한 버전(Steamworks SDK 1.65). 설정 창의 "SDK 설치"가 Client.Add에 넘긴다.</summary>
        public static readonly string UpmInstallId =
            "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#2025.165.0";
    }
}
