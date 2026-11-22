using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.AdMob
{
    /// <summary>
    /// AdMob 제공사 설정. 앱 ID와 광고 위치별 광고 단위 ID는 공개돼도 되는 값이라 에셋에 둔다.
    /// Android 앱 ID는 SDK 설정 파일(GoogleMobileAdsSettings)에도 같은 값이 들어가야 한다. 설정 창이 비교하고 반영한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Ads/AdMob Settings", fileName = "AdMobSettings")]
    public sealed class AdMobSettings : ProviderSettings, IAdUnitDebugOverride
    {
        /// <summary>진단용. 저장하지 않는다 (IAdUnitDebugOverride).</summary>
        [field: NonSerialized]
        public string DebugAdUnitOverride { get; set; }

        /// <summary>Google 공개 테스트 앱 ID (Android). 계정 없이 테스트 광고를 받는다.</summary>
        public static readonly string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";

        /// <summary>Google 공개 테스트 앱 ID (iOS).</summary>
        public static readonly string TestIosAppId = "ca-app-pub-3940256099942544~1458002511";

        /// <summary>Google 공개 보상형 테스트 광고 단위 ID (Android).</summary>
        public static readonly string TestAndroidRewardedUnitId = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>Google 공개 보상형 테스트 광고 단위 ID (iOS).</summary>
        public static readonly string TestIosRewardedUnitId = "ca-app-pub-3940256099942544/1712485313";

        [Serializable]
        public sealed class Placement
        {
            [Tooltip("게임 코드가 쓰는 공통 광고 위치 이름. 예: reward_daily")]
            public string Name = "reward_daily";

            public string AndroidAdUnitId;
            public string IosAdUnitId;
        }

        [SerializeField] private string androidAppId;
        [SerializeField] private string iosAppId;

        [Tooltip("켜면 광고 위치의 광고 단위 ID 대신 Google 공개 테스트 광고 단위를 쓴다. 출시 빌드 전 반드시 끈다.")]
        [SerializeField] private bool forceTestAdUnits = true;

        [SerializeField] private List<Placement> placements = new List<Placement>();

        public string AndroidAppId => androidAppId;

        public string IosAppId => iosAppId;

        public bool ForceTestAdUnits => forceTestAdUnits;

        public IReadOnlyList<Placement> Placements => placements;

        /// <summary>현재 플랫폼에서 이 광고 위치에 쓸 광고 단위 ID. 매핑이 없으면 null.</summary>
        public string ResolveAdUnitId(string placement)
        {
            foreach (var entry in placements)
            {
                if (entry == null || entry.Name != placement) continue;

                var debugOverride = AdUnitDebugOverride.Resolve(DebugAdUnitOverride);
                if (debugOverride != null) return debugOverride;

#if UNITY_IOS
                var configured = entry.IosAdUnitId;
                var test = TestIosRewardedUnitId;
#else
                var configured = entry.AndroidAdUnitId;
                var test = TestAndroidRewardedUnitId;
#endif
                if (forceTestAdUnits) return test;
                return string.IsNullOrWhiteSpace(configured) ? null : configured.Trim();
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>설정 창의 "테스트 ID 채우기". 앱 ID와 reward_daily 위치를 Google 공개 테스트 값으로 채운다.</summary>
        public void FillTestValues()
        {
            androidAppId = TestAndroidAppId;
            iosAppId = TestIosAppId;
            forceTestAdUnits = true;

            Placement daily = null;
            foreach (var entry in placements)
            {
                if (entry != null && entry.Name == "reward_daily") daily = entry;
            }

            if (daily == null)
            {
                daily = new Placement();
                placements.Add(daily);
            }

            daily.AndroidAdUnitId = TestAndroidRewardedUnitId;
            daily.IosAdUnitId = TestIosRewardedUnitId;
        }
#endif
    }
}
