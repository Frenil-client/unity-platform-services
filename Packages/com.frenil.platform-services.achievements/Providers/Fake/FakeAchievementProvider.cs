using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Achievements.Fake
{
    /// <summary>
    /// 가짜 업적 플랫폼(Steam 자리). 사용자마다 진행도와 달성을 정적 저장소에 둬서 서비스를 다시 만들어도 남는다.
    /// 다른 기기에서 달성한 상황을 직접 넣을 수 있다.
    /// </summary>
    public static class FakeAchievementPlatform
    {
        private static readonly Dictionary<string, Dictionary<string, (int progress, bool unlocked)>> s_users =
            new Dictionary<string, Dictionary<string, (int, bool)>>(StringComparer.Ordinal);

        public static int SetCount { get; private set; }

        public static IReadOnlyDictionary<string, (int progress, bool unlocked)> Of(string playerKey) => User(playerKey);

        public static void Set(string playerKey, string platformId, int progress, bool unlocked)
        {
            SetCount++;
            var user = User(playerKey);
            user.TryGetValue(platformId, out var old);
            // 플랫폼도 진행도를 낮추지 않고 달성을 되돌리지 않는다.
            user[platformId] = (Math.Max(old.progress, progress), old.unlocked || unlocked);
        }

        /// <summary>다른 기기에서 달성한 것처럼 플랫폼만 바꾼다.</summary>
        public static void UnlockFromOtherDevice(string playerKey, string platformId, int target) => User(playerKey)[platformId] = (target, true);

        public static void Reset(string playerKey) => User(playerKey).Clear();

        public static void Clear()
        {
            s_users.Clear();
            SetCount = 0;
        }

        private static Dictionary<string, (int progress, bool unlocked)> User(string playerKey)
        {
            var key = playerKey ?? string.Empty;
            if (!s_users.TryGetValue(key, out var user)) s_users[key] = user = new Dictionary<string, (int, bool)>(StringComparer.Ordinal);
            return user;
        }
    }

    /// <summary>SDK 없이 동작하는 가짜 업적 제공사. 오프라인, 반영 실패, 응답 없음, 지연을 주입한다.</summary>
    public sealed class FakeAchievementProvider : AchievementProviderBase
    {
        public const string Id = "fake";

        [Preserve]
        public FakeAchievementProvider(ProviderContext context)
            : base(context)
        {
            Latest = this;
        }

        public static FakeAchievementProvider Latest { get; private set; }

        public bool Offline { get; set; }

        public bool FailSet { get; set; }

        public bool Hang { get; set; }

        public bool FailInitialize { get; set; }

        public float DelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        private string PlayerKey => Context.Player?.PlayerId ?? "_guest";

        public void ResetScenario()
        {
            Offline = false;
            FailSet = false;
            Hang = false;
            FailInitialize = false;
            DelaySeconds = 0f;
        }

        public override Awaitable<Result> InitializeAsync() => AwaitableUtil.Completed(FailInitialize
            ? Result.Fail(ErrorKind.Sdk, "Fake achievements initialize failure.", ProviderId, "FAKE_INIT")
            : Result.Success);

        public override Awaitable<Result<IReadOnlyList<PlatformAchievement>>> FetchAsync()
        {
            if (Hang) return AwaitableUtil.Never<Result<IReadOnlyList<PlatformAchievement>>>();
            return Later(() =>
            {
                if (Offline) return Result<IReadOnlyList<PlatformAchievement>>.Fail(ErrorKind.Network, "Fake platform is offline.", ProviderId, "FAKE_OFFLINE");
                var list = new List<PlatformAchievement>();
                foreach (var pair in FakeAchievementPlatform.Of(PlayerKey)) list.Add(new PlatformAchievement(pair.Key, pair.Value.progress, pair.Value.unlocked));
                return Result<IReadOnlyList<PlatformAchievement>>.Ok(list);
            });
        }

        public override Awaitable<Result> SetProgressAsync(string platformId, int progress, int target)
        {
            if (Hang) return AwaitableUtil.Never<Result>();
            return Later(() =>
            {
                if (Offline) return Result.Fail(ErrorKind.Network, "Fake platform is offline.", ProviderId, "FAKE_OFFLINE");
                if (FailSet) return Result.Fail(ErrorKind.Sdk, "Fake platform rejected the update.", ProviderId, "FAKE_SET");
                FakeAchievementPlatform.Set(PlayerKey, platformId, progress, progress >= target);
                return Result.Success;
            });
        }

        public override Awaitable<Result> ResetAllAsync()
        {
            return Later(() =>
            {
                if (Offline) return Result.Fail(ErrorKind.Network, "Fake platform is offline.", ProviderId, "FAKE_OFFLINE");
                FakeAchievementPlatform.Reset(PlayerKey);
                return Result.Success;
            });
        }

        private Awaitable<T> Later<T>(Func<T> result)
        {
            if (DelaySeconds <= 0f) return AwaitableUtil.Completed(result());
            return LaterAsync(result);
        }

        private async Awaitable<T> LaterAsync<T>(Func<T> result)
        {
            await Delay(DelaySeconds);
            return result();
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            Latest = null;
            ProviderRegistry.Register(AchievementsCategory.Id, Id, context => new FakeAchievementProvider(context));
        }
    }
}
