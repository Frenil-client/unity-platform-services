using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>
    /// 분석 서비스 (SPEC 5.6, 6.2). 한 번의 Track이 프로필의 모든 분석 제공사로 간다(동시 전송).
    /// 동의 전 이벤트는 버리고, 스키마에 없는 이벤트는 보내지 않는다.
    /// </summary>
    public interface IAnalyticsService : IPlatformService
    {
        ConsentState Consent { get; }

        /// <summary>수집 동의를 바꾸고 저장한다. 다음 실행에도 남는다.</summary>
        void SetConsent(ConsentState state);

        /// <summary>보내고 결과를 기다리지 않는다. 게임 코드는 보통 이것을 쓴다.</summary>
        void Track(string eventName, IReadOnlyDictionary<string, object> parameters = null);

        /// <summary>제공사마다 결과를 돌려준다. 테스트와 디버그 화면용.</summary>
        Awaitable<TrackReport> TrackAsync(string eventName, IReadOnlyDictionary<string, object> parameters = null);

        /// <summary>Track 한 번이 끝날 때마다(버림, 거절 포함) 결과를 알린다. 공통 이벤트 통로로 들어온 것도 포함. 디버그 화면용.</summary>
        event System.Action<TrackReport> Tracked;

        /// <summary>동의가 없어 버린 이벤트 수.</summary>
        int DroppedCount { get; }

        /// <summary>제공사마다 스키마와 매핑 표를 검사한다(매핑 누락, 이름 규칙).</summary>
        IReadOnlyDictionary<string, IReadOnlyList<SchemaIssue>> CheckMappings();
    }
}
