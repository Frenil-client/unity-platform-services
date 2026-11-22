namespace Frenil.PlatformServices
{
    /// <summary>
    /// 초기화 단계. 같은 단계의 카테고리는 병렬로, 단계는 값이 작은 것부터 차례로 초기화한다.
    /// </summary>
    public enum InitPhase
    {
        /// <summary>수집 동의 확인.</summary>
        Consent = 0,

        /// <summary>여러 카테고리가 함께 쓰는 SDK 초기화 (Firebase, Steamworks).</summary>
        Vendors = 1,

        /// <summary>계정. 다른 서비스가 사용자 ID를 쓰므로 먼저 한다.</summary>
        Auth = 2,

        /// <summary>분석, 광고, 결제, 저장, 업적.</summary>
        Services = 3,
    }
}
