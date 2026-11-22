namespace Frenil.PlatformServices.Purchase
{
    /// <summary>
    /// 결제 서비스. 뼈대 단계라 공통 멤버(IPlatformService)만 있다.
    /// 기능 멤버, 제공사 기반 클래스, 카테고리 모듈은 M1(미지급 대기열, 폴링 정책)과 M2에서 추가한다 (SPEC 5.1).
    /// </summary>
    public interface IPurchaseService : IPlatformService
    {
    }
}
