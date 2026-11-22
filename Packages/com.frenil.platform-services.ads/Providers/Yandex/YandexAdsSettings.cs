using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.Yandex
{
    /// <summary>
    /// Yandex Mobile Ads 제공사 설정. 광고 위치별 광고 단위 ID(R-M-XXXXXX-Y)만 있다. 앱 ID나 SDK 키는 없다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Ads/Yandex Ads Settings", fileName = "YandexAdsSettings")]
    public sealed class YandexAdsSettings : ProviderSettings, IAdUnitDebugOverride
    {
        /// <summary>진단용. 저장하지 않는다 (IAdUnitDebugOverride).</summary>
        [field: NonSerialized]
        public string DebugAdUnitOverride { get; set; }

        /// <summary>Yandex 공개 보상형 데모 광고 단위. 모든 요청에 테스트 광고를 돌려준다.</summary>
        public static readonly string DemoRewardedUnitId = "demo-rewarded-yandex";

        [Serializable]
        public sealed class Placement
        {
            [Tooltip("게임 코드가 쓰는 공통 광고 위치 이름. 예: reward_daily")]
            public string Name = "reward_daily";

            [Tooltip("Boost 화면에서 받은 광고 단위 ID (R-M-XXXXXX-Y).")]
            public string AndroidAdUnitId;

            public string IosAdUnitId;
        }

        [Tooltip("켜면 광고 위치의 광고 단위 ID 대신 Yandex 데모 광고 단위를 쓴다. 출시 빌드 전 반드시 끈다.")]
        [SerializeField] private bool forceDemoAdUnits = true;

        [SerializeField] private List<Placement> placements = new List<Placement>();

        public bool ForceDemoAdUnits => forceDemoAdUnits;

        public IReadOnlyList<Placement> Placements => placements;

        /// <summary>현재 플랫폼에서 이 광고 위치에 쓸 광고 단위 ID. 매핑이 없으면 null.</summary>
        public string ResolveAdUnitId(string placement)
        {
            foreach (var entry in placements)
            {
                if (entry == null || entry.Name != placement) continue;

                var debugOverride = AdUnitDebugOverride.Resolve(DebugAdUnitOverride);
                if (debugOverride != null) return debugOverride;
                if (forceDemoAdUnits) return DemoRewardedUnitId;

#if UNITY_IOS
                var configured = entry.IosAdUnitId;
#else
                var configured = entry.AndroidAdUnitId;
#endif
                return string.IsNullOrWhiteSpace(configured) ? null : configured.Trim();
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>설정 창의 "데모 ID 채우기". reward_daily 위치를 데모 광고 단위로 채운다.</summary>
        public void FillDemoValues()
        {
            forceDemoAdUnits = true;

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

            daily.AndroidAdUnitId = DemoRewardedUnitId;
            daily.IosAdUnitId = DemoRewardedUnitId;
        }
#endif
    }
}
