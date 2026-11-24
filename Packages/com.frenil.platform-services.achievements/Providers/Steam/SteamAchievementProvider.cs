using System.Collections.Generic;
using Frenil.PlatformServices.Vendors.Steamworks;
using Steamworks;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Achievements.Steam
{
    /// <summary>
    /// Steam 업적 제공사 (SPEC 6.6). 지금 Steam 계정의 업적을 읽고 달성을 기록한다.
    /// - Steam 업적은 달성 여부만 있다. 진행도(progress &lt; target)는 기기 기록에만 두고 Steam에는 달성 때만 보낸다.
    /// - 기록은 SetAchievement → StoreStats → UserStatsStored_t 확인까지. 응답이 없으면 Network로 돌려 반영 대기에 남긴다.
    /// - SDK 1.61부터 통계는 SteamAPI 초기화 때 자동으로 받는다. 받기 전이면 받을 때까지 기다린다.
    /// </summary>
    public sealed class SteamAchievementProvider : AchievementProviderBase
    {
        public const string Id = "steam";

        [Preserve]
        public SteamAchievementProvider(ProviderContext context)
            : base(context)
        {
        }

        private SteamAchievementsSettings Settings => Context.GetSettings<SteamAchievementsSettings>();

        private uint AppId => Settings != null && Settings.Steamworks != null ? Settings.Steamworks.AppId : SteamworksVendor.TestAppId;

        private float Timeout => Settings != null && Settings.Steamworks != null ? Settings.Steamworks.CallbackTimeoutSeconds : 10f;

        public override Awaitable<Result> InitializeAsync() => AwaitableUtil.Completed(SteamworksVendor.Initialize(AppId, ProviderId));

        public override async Awaitable<Result<IReadOnlyList<PlatformAchievement>>> FetchAsync()
        {
            var ready = await WaitForStatsAsync();
            if (!ready.IsSuccess) return Result<IReadOnlyList<PlatformAchievement>>.Fail(ready.Error);

            var list = new List<PlatformAchievement>();
            var settings = Settings;
            if (settings != null && settings.Mappings.Count > 0)
            {
                foreach (var mapping in settings.Mappings)
                {
                    if (mapping == null || string.IsNullOrEmpty(mapping.PlatformId)) continue;
                    if (SteamUserStats.GetAchievement(settings.SteamNameOf(mapping.PlatformId), out var achieved))
                    {
                        list.Add(new PlatformAchievement(mapping.PlatformId, 0, achieved));
                    }
                }
            }
            else
            {
                // 표가 없으면 Steam 이름이 곧 플랫폼 이름이다.
                var count = SteamUserStats.GetNumAchievements();
                for (uint i = 0; i < count; i++)
                {
                    var name = SteamUserStats.GetAchievementName(i);
                    if (SteamUserStats.GetAchievement(name, out var achieved)) list.Add(new PlatformAchievement(name, 0, achieved));
                }
            }

            return Result<IReadOnlyList<PlatformAchievement>>.Ok(list);
        }

        public override async Awaitable<Result> SetProgressAsync(string platformId, int progress, int target)
        {
            // Steam 업적에는 진행도가 없다. 달성 전 진행도는 기기 기록이 들고 있다.
            if (progress < target) return Result.Success;

            var ready = await WaitForStatsAsync();
            if (!ready.IsSuccess) return ready;

            var name = Settings != null ? Settings.SteamNameOf(platformId) : platformId;
            if (SteamUserStats.GetAchievement(name, out var already) && already) return Result.Success;

            if (!SteamUserStats.SetAchievement(name))
            {
                return Result.Fail(ErrorKind.Sdk, $"Steam has no achievement '{name}' (platform id '{platformId}').", ProviderId, "STEAM_UNKNOWN_ACHIEVEMENT");
            }

            return await StoreAsync();
        }

        public override async Awaitable<Result> ResetAllAsync()
        {
            var ready = await WaitForStatsAsync();
            if (!ready.IsSuccess) return ready;

            if (!SteamUserStats.ResetAllStats(true))
            {
                return Result.Fail(ErrorKind.Sdk, "ResetAllStats failed.", ProviderId, "STEAM_RESET");
            }

            return await StoreAsync();
        }

        private async Awaitable<Result> StoreAsync()
        {
            var gameId = (ulong)AppId;
            var stored = await SteamCallbackWaiter.WaitAsync<UserStatsStored_t, EResult?>(
                () => SteamUserStats.StoreStats(),
                data => data.m_nGameID == gameId,
                data => data.m_eResult,
                Timeout,
                () => null);

            if (stored == null)
            {
                return Result.Fail(ErrorKind.Network, $"No StoreStats response in {Timeout:0.#}s.", ProviderId, "STEAM_STORE_TIMEOUT");
            }

            return stored == EResult.k_EResultOK
                ? Result.Success
                : Result.Fail(ErrorKind.Sdk, $"StoreStats failed: {stored}.", ProviderId, stored.ToString());
        }

        /// <summary>초기화 때 자동으로 받는 통계(업적 목록)가 올 때까지 기다린다.</summary>
        private async Awaitable<Result> WaitForStatsAsync()
        {
            if (!SteamworksVendor.IsInitialized)
            {
                return Result.Fail(ErrorKind.NotReady, "Steamworks is not initialized.", ProviderId, "STEAM_NOT_INITIALIZED");
            }

            var end = AppLifecycle.ActiveSeconds + Timeout;
            while (SteamUserStats.GetNumAchievements() == 0)
            {
                if (AppLifecycle.ActiveSeconds >= end)
                {
                    return Result.Fail(ErrorKind.Network, $"Steam stats did not arrive in {Timeout:0.#}s.", ProviderId, "STEAM_STATS_TIMEOUT");
                }

                await Awaitable.NextFrameAsync();
            }

            return Result.Success;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AchievementsCategory.Id, Id, context => new SteamAchievementProvider(context));
        }
    }
}
