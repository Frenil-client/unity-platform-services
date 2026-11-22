using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>모든 카테고리 서비스가 공통으로 가진다.</summary>
    public interface IPlatformService
    {
        /// <summary>이 플랫폼과 설치 상태에서 쓸 수 있는지. false면 게임 UI가 기능을 숨긴다.</summary>
        bool IsSupported { get; }

        ServiceState State { get; }

        /// <summary>실제로 동작 중인 제공사 ID. 순서가 우선순위다.</summary>
        IReadOnlyList<string> ActiveProviders { get; }

        /// <summary>초기화. 여러 번 불러도 한 번만 실행된다. 실패한 뒤 다시 부르면 다시 시도한다.</summary>
        Awaitable<Result> InitializeAsync();
    }
}
