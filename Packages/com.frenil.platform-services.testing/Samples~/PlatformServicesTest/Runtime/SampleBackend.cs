using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.Testing.Ads;
using Frenil.PlatformServices.Testing.Auth;
using Frenil.PlatformServices.Testing.Purchase;

namespace PlatformServicesSample
{
    /// <summary>
    /// 샘플이 쓰는 가짜 서버. 실제 게임 서버가 없으므로 프로세스 안의 가짜 서버로 로그인 검증, 보상과 결제 지급을 흉내 낸다.
    /// 앱을 다시 켜면 서버 상태도 사라진다 (실제 서버와 다른 점).
    /// </summary>
    public static class SampleBackend
    {
        /// <summary>계정 카테고리가 없거나 미지원일 때만 쓰는 고정 사용자 ID.</summary>
        public const string PlayerId = "sample-player";

        public static FakeAuthBackend Auth { get; } = new FakeAuthBackend();

        /// <summary>마지막 로그인 세션 파일. 시나리오가 세션을 지울 때 같은 저장소를 쓴다.</summary>
        public static FileAuthSessionStore AuthSessions { get; } = new FileAuthSessionStore();

        /// <summary>분석 수집 동의 파일. 시나리오가 동의 상태를 바꿀 때 같은 저장소를 쓴다.</summary>
        public static FileConsentStore AnalyticsConsent { get; } = new FileConsentStore();

        /// <summary>저장 사본 폴더. 시나리오가 파일을 깨뜨리거나 지울 때 같은 저장소를 쓴다.</summary>
        public static FileSlotStore SaveSlots { get; } = new FileSlotStore();

        /// <summary>업적 기기 기록.</summary>
        public static FileAchievementStore AchievementRecords { get; } = new FileAchievementStore();

        public static FakeAdRewardBackend AdRewards { get; } = new FakeAdRewardBackend();

        public static FakePurchaseBackend Purchases { get; } = new FakePurchaseBackend();

        /// <summary>
        /// 서비스 초기화 뒤 사용자 ID를 맞춘다. 계정 서비스가 있으면 로그인 결과를 그대로 두고,
        /// 계정 서비스가 미지원이면 고정 사용자 ID를 넣는다. clear면 비운다(사용자 ID 없음 시나리오).
        /// </summary>
        public static void ApplyPlayerId(bool clear = false)
        {
            if (clear)
            {
                PlatformServices.Player.SetPlayerId(null);
                return;
            }

            if (PlatformServices.Player.PlayerId != null) return;
            if (!PlatformAuth.Service.IsSupported) PlatformServices.Player.SetPlayerId(PlayerId);
        }
    }
}
