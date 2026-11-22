using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 제공사별 설정 에셋의 기반. 앱 ID, 광고 단위 ID처럼 공개돼도 되는 값만 둔다.
    /// 비밀 값은 커밋되지 않는 곳에서 읽는다 (SPEC 5.4).
    /// </summary>
    public abstract class ProviderSettings : ScriptableObject
    {
    }
}
