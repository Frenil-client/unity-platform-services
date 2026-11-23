using Frenil.PlatformServices.Testing.Ads;
using Frenil.PlatformServices.Testing.Purchase;

namespace PlatformServicesSample
{
    /// <summary>
    /// 샘플이 쓰는 가짜 서버. 실제 게임 서버가 없으므로 프로세스 안의 가짜 서버로 보상과 결제 지급을 흉내 낸다.
    /// 앱을 다시 켜면 서버 상태도 사라진다 (실제 서버와 다른 점).
    /// </summary>
    public static class SampleBackend
    {
        public const string PlayerId = "sample-player";

        public static FakeAdRewardBackend AdRewards { get; } = new FakeAdRewardBackend();

        public static FakePurchaseBackend Purchases { get; } = new FakePurchaseBackend();
    }
}
