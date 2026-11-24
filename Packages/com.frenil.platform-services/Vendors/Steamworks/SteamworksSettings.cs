using UnityEngine;

namespace Frenil.PlatformServices.Vendors.Steamworks
{
    /// <summary>
    /// Steam 제공사(계정, 업적, Steam Cloud)가 함께 쓰는 설정. 없으면 테스트 앱 480으로 초기화한다.
    /// 세 제공사에 같은 에셋을 연결한다. 앱 ID가 서로 다르면 두 번째부터 초기화가 실패한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Steam/Steamworks Settings", fileName = "SteamworksSettings")]
    public sealed class SteamworksSettings : ProviderSettings
    {
        [Tooltip("Steam 앱 ID. 480은 Valve 공개 테스트 앱(Spacewar)이다.")]
        [SerializeField] private uint _appId = 480;

        [Tooltip("인증 티켓 응답, 업적 기록 응답을 기다리는 시간(초).")]
        [SerializeField] private float _callbackTimeoutSeconds = 10f;

        public uint AppId => _appId == 0 ? SteamworksVendor.TestAppId : _appId;

        public float CallbackTimeoutSeconds => _callbackTimeoutSeconds > 0f ? _callbackTimeoutSeconds : 10f;

        /// <summary>설정 에셋이 없는 제공사가 쓰는 값.</summary>
        public static uint AppIdOf(ProviderSettings settings) => settings is SteamworksSettings steam ? steam.AppId : SteamworksVendor.TestAppId;

        public static float TimeoutOf(ProviderSettings settings) => settings is SteamworksSettings steam ? steam.CallbackTimeoutSeconds : 10f;
    }
}
