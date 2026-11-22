using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>
    /// 광고 제공사 어댑터의 기반. 새 제공사는 이것을 상속하고 ProviderRegistry에 등록한다.
    /// SDK 콜백은 메인 스레드로 넘긴 뒤 결과를 돌려준다.
    /// </summary>
    public abstract class AdProviderBase : IProvider
    {
        protected AdProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>이 제공사가 이 위치의 광고 단위 ID를 가지고 있는지. 없으면 그 위치에서만 건너뛴다.</summary>
        public virtual bool SupportsPlacement(string placement) => true;

        public abstract bool IsReady(string placement);

        public abstract Awaitable<Result> LoadAsync(string placement);

        public abstract Awaitable<Result<AdProviderShowResult>> ShowRewardedAsync(string placement);
    }
}
