using Frenil.PlatformServices;
#if PS_SAMPLE_HAS_ACHIEVEMENTS
using Frenil.PlatformServices.Achievements;
#endif
#if PS_SAMPLE_HAS_ANALYTICS
using Frenil.PlatformServices.Analytics;
#endif
#if PS_SAMPLE_HAS_AUTH
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Testing.Auth;
#endif
#if PS_SAMPLE_HAS_CLOUDSAVE
using Frenil.PlatformServices.CloudSave;
#endif
#if PS_SAMPLE_HAS_ADS
using Frenil.PlatformServices.Testing.Ads;
#endif
#if PS_SAMPLE_HAS_PURCHASE
using Frenil.PlatformServices.Testing.Purchase;
#endif

namespace PlatformServicesSample
{
    /// <summary>
    /// 샘플이 쓰는 가짜 서버. 실제 게임 서버가 없으므로 프로세스 안의 가짜 서버로 로그인 검증, 보상과 결제 지급을 흉내 낸다.
    /// 앱을 다시 켜면 서버 상태도 사라진다 (실제 서버와 다른 점).
    /// 카테고리 패키지가 없으면 그 카테고리 부분은 컴파일하지 않는다.
    /// </summary>
    public static class SampleBackend
    {
        /// <summary>계정 카테고리가 없거나 미지원일 때만 쓰는 고정 사용자 ID.</summary>
        public const string PlayerId = "sample-player";

#if PS_SAMPLE_HAS_AUTH
        public static FakeAuthBackend Auth { get; } = new FakeAuthBackend();

        /// <summary>마지막 로그인 세션 파일. 시나리오가 세션을 지울 때 같은 저장소를 쓴다.</summary>
        public static FileAuthSessionStore AuthSessions { get; } = new FileAuthSessionStore();
#endif

#if PS_SAMPLE_HAS_ANALYTICS
        /// <summary>분석 수집 동의 파일. 시나리오가 동의 상태를 바꿀 때 같은 저장소를 쓴다.</summary>
        public static FileConsentStore AnalyticsConsent { get; } = new FileConsentStore();
#endif

#if PS_SAMPLE_HAS_CLOUDSAVE
        /// <summary>저장 사본 폴더. 시나리오가 파일을 깨뜨리거나 지울 때 같은 저장소를 쓴다.</summary>
        public static FileSlotStore SaveSlots { get; } = new FileSlotStore();
#endif

#if PS_SAMPLE_HAS_ACHIEVEMENTS
        /// <summary>업적 기기 기록.</summary>
        public static FileAchievementStore AchievementRecords { get; } = new FileAchievementStore();
#endif

#if PS_SAMPLE_HAS_ADS
        public static FakeAdRewardBackend AdRewards { get; } = new FakeAdRewardBackend();
#endif

#if PS_SAMPLE_HAS_PURCHASE
        public static FakePurchaseBackend Purchases { get; } = new FakePurchaseBackend();
#endif

        /// <summary>계정 서버와 세션 저장소를 연결한다. 계정 패키지가 없으면 하지 않는다.</summary>
        public static void ConfigureAuth()
        {
#if PS_SAMPLE_HAS_AUTH
            PlatformAuth.Configure(Auth, AuthSessions);
#endif
        }

        /// <summary>업적 정의와 기기 기록을 연결한다. 업적 패키지가 없으면 하지 않는다.</summary>
        public static void ConfigureAchievements()
        {
#if PS_SAMPLE_HAS_ACHIEVEMENTS
            PlatformAchievements.Configure(SampleSaveData.Achievements, AchievementRecords);
#endif
        }

        /// <summary>
        /// 서비스 초기화 뒤 사용자 ID를 맞춘다. 계정 서비스가 있으면 로그인 결과를 그대로 두고,
        /// 계정 서비스가 미지원(또는 계정 패키지 없음)이면 고정 사용자 ID를 넣는다. clear면 비운다(사용자 ID 없음 시나리오).
        /// </summary>
        public static void ApplyPlayerId(bool clear = false)
        {
            if (clear)
            {
                PlatformServices.Player.SetPlayerId(null);
                return;
            }

            if (PlatformServices.Player.PlayerId != null) return;
#if PS_SAMPLE_HAS_AUTH
            if (PlatformAuth.Service.IsSupported) return;
#endif
            PlatformServices.Player.SetPlayerId(PlayerId);
        }
    }
}
