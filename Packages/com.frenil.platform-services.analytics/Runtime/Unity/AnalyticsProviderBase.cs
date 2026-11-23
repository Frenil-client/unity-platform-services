using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>
    /// 분석 제공사 어댑터의 기반. 새 제공사는 이것을 상속하고 ProviderRegistry에 등록한다.
    /// 서비스가 동의, 스키마 검사, 이름 매핑을 끝낸 뒤 SendAsync를 부른다. 제공사는 받은 이름 그대로 보낸다.
    /// </summary>
    public abstract class AnalyticsProviderBase : IProvider
    {
        protected AnalyticsProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        /// <summary>공통 이름 → 제공사 이름. 기본은 그대로 쓴다. Adjust처럼 토큰을 쓰는 제공사는 표를 돌려준다.</summary>
        public virtual EventMapping Mapping => EventMapping.Identity();

        /// <summary>제공사 이름 규칙. 설정 창과 테스트가 매핑 표를 검사할 때 쓴다. 없으면 null.</summary>
        public virtual IEventNameRule NameRule => null;

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>매핑된 이름과 검사를 마친 파라미터로 보낸다.</summary>
        public abstract Awaitable<Result> SendAsync(string eventName, IReadOnlyDictionary<string, object> parameters);

        /// <summary>게임 사용자 ID. 로그아웃이면 null.</summary>
        public virtual void SetUserId(string playerId)
        {
        }

        /// <summary>수집 동의. SDK가 자체 수집(자동 이벤트)을 하면 여기서 끈다.</summary>
        public virtual void SetCollectionEnabled(bool enabled)
        {
        }
    }
}
