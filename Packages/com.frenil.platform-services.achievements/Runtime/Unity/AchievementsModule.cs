using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Frenil.PlatformServices.Achievements.Tests.Editor")]

namespace Frenil.PlatformServices.Achievements
{
    /// <summary>업적 카테고리를 공통 패키지에 알린다. 플랫폼 계정에 묶이므로 단일 제공사.</summary>
    public sealed class AchievementsModule : ICategoryModule
    {
        public string CategoryId => AchievementsCategory.Id;

        public Type ServiceType => typeof(IAchievementService);

        public CompositionMode Mode => CompositionMode.Single;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            if (!(providers[0] is AchievementProviderBase provider))
            {
                throw new InvalidOperationException($"Provider '{providers[0].ProviderId}' is not an {nameof(AchievementProviderBase)}.");
            }

            return new AchievementService(provider);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedAchievementService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new AchievementsModule());
    }

    /// <summary>업적 단축 진입점과 정의 연결.</summary>
    public static class PlatformAchievements
    {
        private static readonly IReadOnlyList<AchievementDefinition> s_none = new AchievementDefinition[0];

        public static IAchievementService Service => PlatformServices.Get<IAchievementService>();

        /// <summary>게임의 업적 정의. Configure 전이면 비어 있고 모든 업적이 ACH_UNKNOWN이다.</summary>
        public static IReadOnlyList<AchievementDefinition> Definitions { get; private set; } = s_none;

        /// <summary>기기 기록 저장소. 비우면 persistentDataPath의 파일.</summary>
        public static IAchievementStore Store { get; private set; }

        /// <summary>서비스 초기화 전에 부른다.</summary>
        public static void Configure(IReadOnlyList<AchievementDefinition> definitions, IAchievementStore store = null)
        {
            Definitions = definitions ?? s_none;
            Store = store;
        }

        public static void Configure(AchievementTableAsset table, IAchievementStore store = null) =>
            Configure(table != null ? table.ToDefinitions() : null, store);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Definitions = s_none;
            Store = null;
        }
    }

    /// <summary>업적 정의 에셋. 공통 ID, 목표, 플랫폼(Steam) 이름.</summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Achievements/Achievement Table", fileName = "AchievementTable")]
    public sealed class AchievementTableAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("게임 코드가 쓰는 공통 ID. 예: first_purchase")]
            public string Id = "first_purchase";

            [Tooltip("1이면 한 번에 달성, 그 이상이면 진행도 업적(예: 광고 5번 보기).")]
            public int Target = 1;

            [Tooltip("Steamworks 파트너 사이트에 등록한 API 이름. 비우면 공통 ID.")]
            public string SteamApiName;
        }

        [SerializeField] private List<Entry> entries = new List<Entry>();

        public IReadOnlyList<Entry> Entries => entries;

        public IReadOnlyList<AchievementDefinition> ToDefinitions()
        {
            var list = new List<AchievementDefinition>();
            foreach (var e in entries)
            {
                if (e == null || string.IsNullOrWhiteSpace(e.Id)) continue;
                list.Add(new AchievementDefinition(e.Id.Trim(), e.Target, e.SteamApiName?.Trim()));
            }

            return list;
        }
    }
}
