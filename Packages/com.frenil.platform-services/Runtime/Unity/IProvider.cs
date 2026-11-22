using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 제공사 어댑터 공통. 카테고리 패키지가 이것을 상속한 제공사 기반 클래스를 둔다.
    /// </summary>
    public interface IProvider
    {
        string ProviderId { get; }

        Awaitable<Result> InitializeAsync();
    }
}
