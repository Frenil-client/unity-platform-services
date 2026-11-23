using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Testing.Ads;
using Frenil.PlatformServices.Testing.Auth;
using Frenil.PlatformServices.Testing.Purchase;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 게임이 쓰는 플랫폼 서비스(계정, 광고 보상, 결제, 분석, 저장, 업적)의 조립 지점.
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

        private const string AnalyticsSchemaResource = "LobbyAnalyticsSchema";

        /// <summary>게임 이벤트를 기록한다. 수집 동의 전이면 버린다.</summary>
        public static void Track(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            Configure();
            PlatformAnalytics.Service.Track(eventName, parameters);
        }

        /// <summary>
        /// 서비스 초기화 전에 수집 동의를 묻는다(SPEC 5.3 초기화 1단계). 한 번 답하면 저장돼 다시 묻지 않는다.
        /// 답을 받기 전에 나간 이벤트는 버린다.
        /// </summary>
        public static async Awaitable AskAnalyticsConsentAsync(System.Func<Awaitable<bool>> ask)
        {
            Configure();
            var analytics = PlatformAnalytics.Service;
            if (!analytics.IsSupported || analytics.Consent != ConsentState.Unknown) return;

            var granted = await ask();
            analytics.SetConsent(granted ? ConsentState.Granted : ConsentState.Denied);
            LobbyLog.Info($"분석 수집 동의: {(granted ? "동의" : "거절")}");
        }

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
        /// 서버를 연결하고 플랫폼 서비스를 초기화한다(자동 로그인 포함). 지난 실행에서 끝나지 않은 광고 보상과 구매는
        /// 로그인과 초기화 안에서 패키지가 다시 보낸다(SPEC 5.3 초기화 5단계). 그다음 진행 저장을 불러온다. 여러 화면이 불러도 한 번만 한다.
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

                // 구매 복구와 광고 보상 재전송은 초기화(로그인) 안에서 패키지가 스스로 시작한다. 알림을 먼저 건다.
                BindServices();

                var result = await PlatformServices.InitializeAsync();
                if (!result.IsSuccess) LobbyLog.Warning($"플랫폼 서비스 초기화 일부 실패: {result.Error}");

                Wallet.Bind(PlatformServices.Player.PlayerId);
                IsInitialized = true;

                if (PlatformServices.Player.PlayerId == null) return;
                await AfterSignInAsync();
            }
            finally
            {
                s_initializing = false;
            }
        }

        /// <summary>
        /// 로그인한 뒤(또는 계정이 바뀐 뒤) 그 사용자의 진행 저장을 불러온다.
        /// 남은 광고 보상과 구매는 로그인할 때 패키지가 스스로 다시 보내고 Granted로 알린다(BindServices, Configure에서 구독).
        /// </summary>
        public static Awaitable AfterSignInAsync() => GameProgress.LoadAsync();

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

            // 분석: 이벤트 정의는 에셋(Resources/LobbyAnalyticsSchema). 로그인, 광고 보상, 구매는 패키지가 내보내고 스키마에 있으면 기록된다.
            PlatformAnalytics.Configure(Resources.Load<AnalyticsSchemaAsset>(AnalyticsSchemaResource));

            // 진행 저장(선택한 캐릭터·코스튬·챕터)과 업적.
            GameProgress.Configure();
        }

        /// <summary>서비스 인스턴스는 Build 때 정해진다. 초기화 전에 사용자 변경과 복구 지급 알림을 건다.</summary>
        private static void BindServices()
        {
            if (s_auth != null) s_auth.UserChanged -= OnUserChanged;
            if (s_purchase != null) s_purchase.Granted -= OnPurchaseRecovered;

            s_auth = PlatformAuth.Service;
            s_purchase = PlatformPurchase.Service;
            s_auth.UserChanged += OnUserChanged;
            s_purchase.Granted += OnPurchaseRecovered;
            GameProgress.Bind(PlatformAchievements.Service);
            Wallet.Bind(PlatformServices.Player.PlayerId);
        }

        private static void OnUserChanged(AuthUser user)
        {
            Wallet.Bind(user?.PlayerId);
        }

        private static void OnPurchaseRecovered(PurchaseResult result)
        {
            GameProgress.Unlock(GameProgress.FirstPurchase);
            Wallet.Add(PlatformServices.Player.PlayerId, "iap:" + result.TransactionId, GemsFor(result.ProductId), $"복구된 구매 {result.ProductId}");
        }
    }
}
