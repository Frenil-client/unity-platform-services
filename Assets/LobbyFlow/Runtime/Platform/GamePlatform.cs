using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Testing.Ads;
using Frenil.PlatformServices.Testing.Auth;
using Frenil.PlatformServices.Testing.Purchase;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 게임이 쓰는 플랫폼 서비스(계정, 광고 보상, 결제)의 조립 지점.
    /// 게임 서버가 없는 데모라 com.frenil.platform-services.testing의 가짜 서버를 서버 자리에 둔다.
    /// 실제 게임은 여기서 IAuthBackend, IAdRewardBackend, IPurchaseBackend를 자기 서버 API로 바꾼다.
    /// </summary>
    public static class GamePlatform
    {
        public const string RewardPlacement = "reward_daily";
        public const int AdRewardGems = 30;

        /// <summary>상품을 보석으로 바꾸는 표. 실제 게임은 서버가 상품 정의를 갖는다.</summary>
        private static readonly Dictionary<string, int> s_productGems = new()
        {
            { "gem_100", 100 },
            { "starter_pack", 500 },
        };

        private static bool s_configured;
        private static bool s_initializing;
        private static IAuthService s_auth;
        private static IPurchaseService s_purchase;

        public static FakeAuthBackend AuthServer { get; private set; }

        public static FakeAdRewardBackend RewardServer { get; private set; }

        public static FakePurchaseBackend PurchaseServer { get; private set; }

        public static GemWallet Wallet { get; } = new();

        public static bool IsInitialized { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_configured = false;
            s_initializing = false;
            s_auth = null;
            s_purchase = null;
            IsInitialized = false;
            AuthServer = null;
            RewardServer = null;
            PurchaseServer = null;
        }

        /// <summary>
        /// 서버를 연결하고 플랫폼 서비스를 초기화한다(자동 로그인 포함). 그다음 지난 실행에서 끝나지 않은
        /// 광고 보상과 구매를 다시 보낸다(SPEC 5.3 초기화 5단계). 여러 화면이 불러도 한 번만 한다.
        /// </summary>
        public static async Awaitable InitializeAsync()
        {
            if (IsInitialized) return;
            if (s_initializing)
            {
                while (s_initializing) await Awaitable.NextFrameAsync();
                return;
            }

            s_initializing = true;
            try
            {
                Configure();

                var result = await PlatformServices.InitializeAsync();
                if (!result.IsSuccess) LobbyLog.Warning($"플랫폼 서비스 초기화 일부 실패: {result.Error}");

                BindServices();
                IsInitialized = true;

                if (PlatformServices.Player.PlayerId == null) return;
                await ResumePendingAsync();
            }
            finally
            {
                s_initializing = false;
            }
        }

        /// <summary>로그인한 뒤(또는 계정이 바뀐 뒤) 남은 광고 보상과 구매를 다시 보낸다.</summary>
        public static async Awaitable ResumePendingAsync()
        {
            var rewards = PlatformAds.Rewards;
            if (rewards != null && rewards.Pending.Count > 0)
            {
                var granted = await rewards.ProcessPendingAsync();
                LobbyLog.Info($"대기 중이던 광고 보상 {granted}건 지급 확인");
            }

            if (s_purchase != null && s_purchase.IsSupported && s_purchase.State == ServiceState.Ready)
            {
                var recovered = await s_purchase.RecoverAsync();
                if (recovered > 0) LobbyLog.Info($"미지급 구매 복구 {recovered}건");
            }
        }

        /// <summary>구매 결과(직접 구매와 복구 모두)를 보석으로 바꾼다.</summary>
        public static int GemsFor(string productId) => s_productGems.TryGetValue(productId, out var gems) ? gems : 0;

        private static void Configure()
        {
            if (s_configured) return;
            s_configured = true;

            AuthServer = new FakeAuthBackend();
            RewardServer = new FakeAdRewardBackend { RewardAmount = AdRewardGems };
            PurchaseServer = new FakePurchaseBackend();

            PlatformAuth.Configure(AuthServer);
            var rewards = PlatformAds.ConfigureRewards(RewardServer);
            rewards.Granted += grant => Wallet.Add(PlatformServices.Player.PlayerId, "ad:" + grant.WatchId, grant.Amount, $"대기 중이던 광고 보상 {grant.WatchId}");
            PlatformPurchase.Configure(PurchaseServer);
        }

        /// <summary>서비스 인스턴스는 Build 때 정해진다. 사용자 변경과 복구 지급 알림을 건다.</summary>
        private static void BindServices()
        {
            if (s_auth != null) s_auth.UserChanged -= OnUserChanged;
            if (s_purchase != null) s_purchase.Granted -= OnPurchaseRecovered;

            s_auth = PlatformAuth.Service;
            s_purchase = PlatformPurchase.Service;
            s_auth.UserChanged += OnUserChanged;
            s_purchase.Granted += OnPurchaseRecovered;
            Wallet.Bind(PlatformServices.Player.PlayerId);
        }

        private static void OnUserChanged(AuthUser user)
        {
            Wallet.Bind(user?.PlayerId);
        }

        private static void OnPurchaseRecovered(PurchaseResult result)
        {
            Wallet.Add(PlatformServices.Player.PlayerId, "iap:" + result.TransactionId, GemsFor(result.ProductId), $"복구된 구매 {result.ProductId}");
        }
    }
}
