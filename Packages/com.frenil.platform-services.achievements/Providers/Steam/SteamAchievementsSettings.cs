using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Vendors.Steamworks;
using UnityEngine;

namespace Frenil.PlatformServices.Achievements.Steam
{
    /// <summary>
    /// Steam 업적 설정. 게임 업적의 플랫폼 이름(PlatformId)을 Steamworks 파트너 사이트에 등록한 API 이름에 묶는다.
    /// 표에 없는 업적은 PlatformId를 그대로 API 이름으로 쓴다. 테스트 앱 480은 Spacewar 업적만 있으므로 표로 묶는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Steam/Steam Achievements Settings", fileName = "SteamAchievementsSettings")]
    public sealed class SteamAchievementsSettings : ProviderSettings
    {
        [Serializable]
        public sealed class Mapping
        {
            [Tooltip("게임 업적 정의의 PlatformId.")]
            public string PlatformId;

            [Tooltip("Steam 업적 API 이름. 480(Spacewar) 예: ACH_WIN_ONE_GAME")]
            public string SteamName;
        }

        [Tooltip("Steamworks 초기화 설정(앱 ID). 비우면 480.")]
        [SerializeField] private SteamworksSettings _steamworks;

        [SerializeField] private List<Mapping> _mappings = new List<Mapping>();

        public SteamworksSettings Steamworks => _steamworks;

        public IReadOnlyList<Mapping> Mappings => _mappings;

        public string SteamNameOf(string platformId)
        {
            foreach (var mapping in _mappings)
            {
                if (mapping != null && mapping.PlatformId == platformId && !string.IsNullOrEmpty(mapping.SteamName)) return mapping.SteamName;
            }

            return platformId;
        }

        /// <summary>에디터 도구와 테스트가 표를 채운다.</summary>
        public void SetMappings(IEnumerable<Mapping> mappings, SteamworksSettings steamworks = null)
        {
            _mappings = new List<Mapping>(mappings);
            if (steamworks != null) _steamworks = steamworks;
        }
    }
}
