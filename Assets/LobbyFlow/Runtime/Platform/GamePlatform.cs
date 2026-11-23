using System;
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Auth.Fake;
using Frenil.PlatformServices.Purchase;
using LobbyFlow.UI;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 게임이 쓰는 플랫폼 서비스(계정, 광고 보상, 결제, 분석, 저장, 업적)의 조립 지점.
    /// 게임 서버 자리에는 파일에 기록이 남는 데모 서버(DemoServer)를 둔다. 실제 게임은 여기서 서버 API를 바꾼다.
    /// 계정은 가짜 SDK(fake)로 게스트와 데모 계정 A, B를 고를 수 있다.
    /// </summary>
    public static class GamePlatform
    {
        public const string RewardPlacement = "reward_daily";
        public const int AdRewardGems = DemoServer.AdReward;

        /// <summary>로그인 창에서 고르는 데모 계정. 가짜 SDK의 사용자 ID와 보여 줄 이름.</summary>
        public static readonly IReadOnlyList<(string Id, string Name)> DemoAccounts = new[]
        {
            ("demo-a", "데모 계정 A"),
            ("demo-b", "데모 계정 B"),
        };

        // 실제 SDK는 기기에 로그인을 기억한다. 가짜 SDK는 메모리에만 두므로 데모가 대신 기억한다.
        private const string SdkUserKey = "lobbyflow.sdk.user";
        private const string SdkAnonymousKey = "lobbyflow.sdk.anonymous";
        private const string AnalyticsSchemaResource = "LobbyAnalyticsSchema";
        private const int RecentEventLimit = 8;

        private static readonly List<string> s_recentEvents = new();
        private static bool s_configured;
        private static bool s_initializing;
        private static IAuthService s_auth;
        private static IPurchaseService s_purchase;
        private static IAnalyticsService s_analytics;

        public static DemoServer Server { get; private set; }

        public static GemWallet Wallet { get; } = new();

        public static bool IsInitialized { get; private set; }

        /// <summary>최근 분석 기록(개발자 메뉴). 위가 최신.</summary>
        public static IReadOnlyList<string> RecentEvents => s_recentEvents;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_configured = false;
            s_initializing = false;
            s_auth = null;
            s_purchase = null;
            s_analytics = null;
            s_recentEvents.Clear();
            IsInitialized = false;
            Server = null;
            Wallet.Attach(null);
        }

        // ------------------------------------------------------------ 초기화

        /// <summary>
        /// 서버를 연결하고 플랫폼 서비스를 초기화한다. 지난번에 로그인해 둔 SDK 사용자가 있으면 자동 로그인한다.
        /// 지난 실행에서 끝나지 않은 광고 보상과 구매는 로그인과 초기화 안에서 패키지가 다시 보낸다(SPEC 5.3 초기화 5단계).
        /// 그다음 진행 저장을 불러온다. 여러 화면이 불러도 한 번만 한다.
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

        /// <summary>로그인한 뒤(또는 계정이 바뀐 뒤) 그 사용자의 진행 저장을 불러온다.</summary>
        public static Awaitable AfterSignInAsync() => GameProgress.LoadAsync();

        private static void Configure()
        {
            if (s_configured) return;
            s_configured = true;

            Server = new DemoServer();
            Wallet.Attach(Server);

            // 지난번에 로그인해 둔 SDK 사용자가 있을 때만 자동 로그인한다. 없으면 Boot가 로그인 화면을 보여 준다.
            var remembered = PlayerPrefs.GetString(SdkUserKey, string.Empty);
            if (remembered.Length > 0) FakeAuthProvider.SwitchAccount(remembered, PlayerPrefs.GetInt(SdkAnonymousKey, 0) == 1);
            PlatformAuth.Configure(Server, autoSignIn: remembered.Length > 0);

            var rewards = PlatformAds.ConfigureRewards(Server);
            rewards.Granted += grant =>
            {
                LobbyLog.Info($"대기 중이던 광고 보상 지급: {grant.WatchId}");
                MessageToast.Show($"확인이 늦었던 광고 보상 보석 {grant.Amount}개가 지급되었습니다.");
            };
            PlatformPurchase.Configure(Server);

            // 분석: 이벤트 정의는 에셋(Resources/LobbyAnalyticsSchema). 로그인, 광고 보상, 구매, 업적은 패키지가 내보낸다.
            PlatformAnalytics.Configure(Resources.Load<AnalyticsSchemaAsset>(AnalyticsSchemaResource));

            // 진행 저장(선택, 살펴본 캐릭터, 들어간 챕터)과 업적.
            GameProgress.Configure();
        }

        /// <summary>서비스 인스턴스는 Build 때 정해진다. 초기화 전에 사용자 변경, 복구 지급, 분석 기록 알림을 건다.</summary>
        private static void BindServices()
        {
            if (s_auth != null) s_auth.UserChanged -= OnUserChanged;
            if (s_purchase != null) s_purchase.Granted -= OnPurchaseRecovered;
            if (s_analytics != null) s_analytics.Tracked -= OnTracked;

            s_auth = PlatformAuth.Service;
            s_purchase = PlatformPurchase.Service;
            s_analytics = PlatformAnalytics.Service;
            s_auth.UserChanged += OnUserChanged;
            s_purchase.Granted += OnPurchaseRecovered;
            s_analytics.Tracked += OnTracked;
            GameProgress.Bind(PlatformAchievements.Service);
        }

        private static void OnUserChanged(AuthUser user)
        {
            Wallet.Bind(user?.PlayerId);

            // 가짜 SDK의 로그인을 기기에 기억한다(실제 SDK가 하는 일). 로그아웃하면 지운다.
            if (user == null)
            {
                PlayerPrefs.DeleteKey(SdkUserKey);
                PlayerPrefs.DeleteKey(SdkAnonymousKey);
            }
            else
            {
                PlayerPrefs.SetString(SdkUserKey, user.ProviderUserId);
                PlayerPrefs.SetInt(SdkAnonymousKey, user.IsAnonymous ? 1 : 0);
            }

            PlayerPrefs.Save();
        }

        private static void OnPurchaseRecovered(PurchaseResult result)
        {
            GameProgress.Unlock(GameProgress.FirstPurchase);
            if (result.AlreadyGranted) return;
            LobbyLog.Info($"지난 구매 지급: {result.ProductId}");
            MessageToast.Show($"확인이 늦었던 구매({ProductName(result.ProductId)})가 지급되었습니다.");
        }

        private static void OnTracked(TrackReport report)
        {
            string line;
            if (report.Dropped) line = $"{report.EventName} · 버림(수집 동의 없음)";
            else if (report.Rejected) line = $"{report.EventName} · 정의와 다름";
            else
            {
                var providers = new List<string>();
                foreach (var provider in report.Providers) providers.Add($"{provider.ProviderId} {(provider.Outcome == TrackOutcome.Sent ? "✓" : provider.Outcome.ToString())}");
                line = $"{report.EventName} → {string.Join(", ", providers)}";
            }

            s_recentEvents.Insert(0, $"{DateTime.Now:HH:mm:ss} {line}");
            if (s_recentEvents.Count > RecentEventLimit) s_recentEvents.RemoveAt(s_recentEvents.Count - 1);
        }

        // ------------------------------------------------------------ 계정

        /// <summary>보여 줄 계정 이름. 게스트, 데모 계정 A/B, 그 밖에는 SDK 이름.</summary>
        public static string AccountName(AuthUser user)
        {
            if (user == null) return "로그인 안 됨";
            if (user.IsAnonymous) return "게스트";
            foreach (var account in DemoAccounts)
            {
                if (account.Id == user.ProviderUserId) return account.Name;
            }

            return string.IsNullOrEmpty(user.DisplayName) ? user.ProviderUserId : user.DisplayName;
        }

        /// <summary>
        /// 로그인한다. accountId가 null이면 게스트(창 없는 익명 로그인), 아니면 그 데모 계정(로그인 창).
        /// 이미 로그인해 있으면 먼저 로그아웃한다(계정 전환). 성공하면 그 사용자의 진행을 불러온다.
        /// </summary>
        public static async Awaitable<Result<AuthUser>> SignInAsync(string accountId)
        {
            var auth = PlatformAuth.Service;
            if (!auth.IsSupported) return Result<AuthUser>.Fail(ErrorKind.NotSupported, "No auth provider.");

            if (auth.CurrentUser != null)
            {
                var signOut = await auth.SignOutAsync();
                if (!signOut.IsSuccess) return Result<AuthUser>.Fail(signOut.Error);
            }

            var fake = FakeAuthProvider.Latest;
            if (fake != null) fake.InteractiveUserId = accountId;

            var result = await auth.SignInAsync(accountId != null);
            if (result.IsSuccess)
            {
                LobbyLog.Info($"로그인: {AccountName(result.Value)} · {result.Value.PlayerId}{(result.Value.IsNewPlayer ? " (새 사용자)" : string.Empty)}");
                await AfterSignInAsync();
            }
            else
            {
                LobbyLog.Warning($"로그인 실패: {result.Error}");
            }

            return result;
        }

        /// <summary>
        /// 게스트 진행을 데모 계정에 연결한다. 서버가 계정을 지금 게임 사용자에 묶은 뒤 그 계정으로 다시 로그인한다(사용자 ID 그대로).
        /// 이미 다른 진행이 있는 계정이면 Backend(ACCOUNT_IN_USE).
        /// </summary>
        public static async Awaitable<Result<AuthUser>> LinkAsync(string accountId)
        {
            var user = PlatformAuth.Service.CurrentUser;
            if (user == null || !user.IsAnonymous) return Result<AuthUser>.Fail(ErrorKind.NotReady, "Only a guest can link an account.");

            var link = Server.LinkAccount(user.PlayerId, user.ProviderId, accountId);
            if (!link.IsSuccess) return Result<AuthUser>.Fail(link.Error);

            var result = await SignInAsync(accountId);
            if (result.IsSuccess) LobbyLog.Info($"계정 연결: {user.PlayerId} → {AccountName(result.Value)}");
            return result;
        }

        public static async Awaitable<Result> SignOutAsync()
        {
            var result = await PlatformAuth.Service.SignOutAsync();
            if (result.IsSuccess) LobbyLog.Info("로그아웃");
            return result;
        }

        // ------------------------------------------------------------ 분석

        /// <summary>게임 이벤트를 기록한다. 수집 동의 전이면 버린다.</summary>
        public static void Track(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            Configure();
            PlatformAnalytics.Service.Track(eventName, parameters);
        }

        /// <summary>
        /// 서비스 초기화 전에 수집 동의를 묻는다(SPEC 5.3 초기화 1단계). 한 번 답하면 저장돼 다시 묻지 않는다.
        /// 답을 받기 전에 나간 이벤트는 버린다. 설정 창에서 바꿀 수 있다.
        /// </summary>
        public static async Awaitable AskAnalyticsConsentAsync(Func<Awaitable<bool>> ask)
        {
            Configure();
            var analytics = PlatformAnalytics.Service;
            if (!analytics.IsSupported || analytics.Consent != ConsentState.Unknown) return;

            var granted = await ask();
            SetAnalyticsConsent(granted);
        }

        public static void SetAnalyticsConsent(bool granted)
        {
            Configure();
            PlatformAnalytics.Service.SetConsent(granted ? ConsentState.Granted : ConsentState.Denied);
            LobbyLog.Info($"분석 수집 동의: {(granted ? "동의" : "거절")}");
        }

        // ------------------------------------------------------------ 광고, 상품, 던전

        public static bool OwnsRemoveAds => Server != null && Server.OwnsRemoveAds(PlatformServices.Player.PlayerId);

        public static int AdsLeftToday => Server == null ? 0 : Server.AdsLeftToday(PlatformServices.Player.PlayerId);

        /// <summary>광고 제거를 샀으면 광고 없이 보상을 요청한다. 서버 확인, 하루 한도, 대기열은 광고를 본 것과 같다.</summary>
        public static Awaitable<Result<AdRewardGrant>> ClaimAdFreeRewardAsync()
        {
            var watchId = "ad-free:" + Guid.NewGuid().ToString("N");
            var shown = new AdShowResult(RewardPlacement, "ad-free", AdShowOutcome.Completed, watchId, new List<string>());
            return PlatformAds.ClaimRewardAsync(shown);
        }

        public static string ProductName(string productId)
        {
            switch (productId)
            {
                case DemoServer.GemPack: return "보석 100개";
                case DemoServer.StarterPack: return "스타터 팩";
                case DemoServer.RemoveAds: return "광고 제거";
                default: return productId;
            }
        }

        /// <summary>던전 클리어 보상을 받고 기록한다. 보상 보석 수, 실패면 Network 등.</summary>
        public static async Awaitable<Result<int>> ClearStageAsync(string chapterId)
        {
            var playerId = PlatformServices.Player.PlayerId;
            if (Server == null || string.IsNullOrEmpty(playerId)) return Result<int>.Fail(ErrorKind.NotReady, "Not signed in.");

            var result = await Server.ClearStageAsync(playerId, chapterId, "clear:" + Guid.NewGuid().ToString("N"));
            if (!result.IsSuccess) return result;

            Track("stage_cleared", new Dictionary<string, object> { { "chapter_id", chapterId }, { "reward", result.Value } });
            GameProgress.Unlock(GameProgress.FirstClear);
            return result;
        }
    }
}
