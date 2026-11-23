using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Frenil.PlatformServices.Achievements
{
    public static class AchievementsCategory
    {
        public static readonly string Id = "achievements";
    }

    /// <summary>플랫폼이 알려 준 업적 상태. Id는 플랫폼 이름(PlatformId).</summary>
    public readonly struct PlatformAchievement
    {
        public PlatformAchievement(string platformId, int progress, bool unlocked)
        {
            PlatformId = platformId;
            Progress = progress;
            Unlocked = unlocked;
        }

        public string PlatformId { get; }

        public int Progress { get; }

        public bool Unlocked { get; }
    }

    /// <summary>
    /// 업적 제공사 어댑터의 기반. 서비스가 정의 확인, 기기 기록, 반영 대기를 끝낸 뒤 플랫폼 이름(PlatformId)으로 부른다.
    /// </summary>
    public abstract class AchievementProviderBase : IProvider
    {
        protected AchievementProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>지금 사용자의 업적 상태. 다른 기기 달성을 받는다.</summary>
        public abstract Awaitable<Result<IReadOnlyList<PlatformAchievement>>> FetchAsync();

        /// <summary>진행도를 보낸다. progress가 target이면 달성이다.</summary>
        public abstract Awaitable<Result> SetProgressAsync(string platformId, int progress, int target);

        /// <summary>모두 초기화(개발용). Steam은 RequestCurrentStats 뒤 ResetAllStats(true).</summary>
        public abstract Awaitable<Result> ResetAllAsync();
    }

    /// <summary>기기 안 업적 기록 저장소. 사용자마다 따로 둔다.</summary>
    public interface IAchievementStore
    {
        string Load(string playerKey);

        void Save(string playerKey, string data);
    }

    public sealed class FileAchievementStore : IAchievementStore
    {
        public FileAchievementStore(string folder = null)
        {
            Folder = folder ?? Path.Combine(Application.persistentDataPath, "PlatformServices", "achievements");
        }

        public string Folder { get; }

        public string Load(string playerKey)
        {
            var path = PathOf(playerKey);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public void Save(string playerKey, string data)
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOf(playerKey), data ?? string.Empty);
        }

        private string PathOf(string playerKey)
        {
            var safe = new System.Text.StringBuilder();
            foreach (var c in playerKey ?? "_") safe.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return Path.Combine(Folder, safe + ".txt");
        }
    }

    public sealed class MemoryAchievementStore : IAchievementStore
    {
        private readonly Dictionary<string, string> _data = new Dictionary<string, string>();

        public string Load(string playerKey) => _data.TryGetValue(playerKey ?? string.Empty, out var data) ? data : null;

        public void Save(string playerKey, string data) => _data[playerKey ?? string.Empty] = data;
    }
}
