using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>광고 카테고리를 공통 패키지에 알린다.</summary>
    public sealed class AdsModule : ICategoryModule
    {
        /// <summary>제공사 하나의 불러오기를 기다리는 최대 시간(초). 넘으면 Network 오류로 보고 다음 요청 때 다시 불러온다.</summary>
        public static float LoadTimeoutSeconds { get; set; } = 30f;

        public string CategoryId => AdsCategory.Id;

        public Type ServiceType => typeof(IAdService);

        public CompositionMode Mode => CompositionMode.Priority;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            var adProviders = new List<AdProviderBase>(providers.Count);
            foreach (var provider in providers)
            {
                if (provider is AdProviderBase ad) adProviders.Add(ad);
                else throw new InvalidOperationException($"Provider '{provider.ProviderId}' is not an {nameof(AdProviderBase)}.");
            }

            return new AdService(adProviders, LoadTimeoutSeconds);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedAdService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new AdsModule());
    }

    /// <summary>광고 서비스 단축 진입점.</summary>
    public static class PlatformAds
    {
        public static IAdService Service => PlatformServices.Get<IAdService>();

        /// <summary>보상 지급 요청기. ConfigureRewards 전이면 null.</summary>
        public static AdRewardClaimer Rewards { get; private set; }

        private static Action<string> s_onPlayerChanged;

        /// <summary>
        /// 게임 서버의 보상 지급 API를 연결한다. store를 비우면 persistentDataPath의 파일에 대기열을 저장한다.
        /// autoProcessPending이면 지난 실행에서 남은 보상을 스스로 보낸다: 로그인할 때(사용자가 바뀔 때),
        /// 이미 로그인한 뒤 연결했으면 다음 프레임에. 결과는 Rewards.Granted로 알리므로 연결한 바로 뒤에 구독한다.
        /// </summary>
        public static AdRewardClaimer ConfigureRewards(IAdRewardBackend backend, IRewardClaimStore store = null,
            RewardClaimPolicy policy = null, bool autoProcessPending = true)
        {
            var player = PlatformServices.Player;
            if (s_onPlayerChanged != null) player.PlayerIdChanged -= s_onPlayerChanged;
            s_onPlayerChanged = null;

            var claimer = new AdRewardClaimer(backend, store ?? new FileRewardClaimStore(), policy);
            Rewards = claimer;
            if (!autoProcessPending) return claimer;

            s_onPlayerChanged = playerId =>
            {
                if (!string.IsNullOrEmpty(playerId)) claimer.ProcessPendingInBackground(false);
            };
            player.PlayerIdChanged += s_onPlayerChanged;
            if (!string.IsNullOrEmpty(player.PlayerId)) claimer.ProcessPendingInBackground(true);
            return claimer;
        }

        /// <summary>현재 사용자(PlatformServices.Player)로 보상을 요청한다.</summary>
        public static Awaitable<Result<AdRewardGrant>> ClaimRewardAsync(AdShowResult shown)
        {
            if (Rewards == null)
            {
                return AwaitableUtil.Completed(Result<AdRewardGrant>.Fail(ErrorKind.NotSupported,
                    "No reward backend. Call PlatformAds.ConfigureRewards first."));
            }

            return Rewards.ClaimAsync(shown, PlatformServices.Player.PlayerId);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Rewards = null;
            s_onPlayerChanged = null;
        }
    }
}
