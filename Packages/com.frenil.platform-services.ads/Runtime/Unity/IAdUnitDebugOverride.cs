using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>
    /// 진단용. 실제 SDK 제공사의 설정이 구현한다. 실행 중에만 광고 단위 ID를 바꿔 실제 SDK가 진짜 오류를 돌려주게 하고,
    /// 서비스가 다른 제공사로 대체하는지 확인한다(실제 SDK 교차 검증). 저장되지 않고 개발 빌드에서만 적용된다.
    /// </summary>
    public interface IAdUnitDebugOverride
    {
        /// <summary>null이면 덮어쓰지 않는다.</summary>
        string DebugAdUnitOverride { get; set; }
    }

    public static class AdUnitDebugOverride
    {
        /// <summary>어느 광고 네트워크에도 없는 광고 단위 ID. 불러오기가 실제 SDK 오류로 실패한다.</summary>
        public static readonly string InvalidAdUnitId = "ps-debug-invalid-ad-unit";

        /// <summary>개발 빌드에서 덮어쓰기가 켜져 있으면 그 값을, 아니면 null.</summary>
        public static string Resolve(string overrideValue)
        {
            return Debug.isDebugBuild && !string.IsNullOrEmpty(overrideValue) ? overrideValue : null;
        }
    }
}
