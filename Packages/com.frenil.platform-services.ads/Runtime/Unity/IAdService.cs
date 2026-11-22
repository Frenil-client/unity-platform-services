using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>
    /// 보상형 광고. 광고 위치(placement)는 공통 이름(예: "reward_daily")이고,
    /// 제공사별 실제 광고 단위 ID는 프로필의 제공사 설정에서 매핑한다.
    /// </summary>
    public interface IAdService : IPlatformService
    {
        /// <summary>어느 제공사든 이 위치의 광고가 준비됐는지.</summary>
        bool IsReady(string placement);

        /// <summary>이 위치를 가진 제공사 중 준비되지 않은 제공사가 광고를 불러온다.</summary>
        Awaitable<Result> LoadAsync(string placement);

        /// <summary>
        /// 우선순위 순서로 준비된 첫 제공사가 표시한다. 표시에 실패하면 같은 요청 안에서 다음 준비된 제공사로 넘긴다.
        /// 끝까지 시청과 중간에 닫음은 성공 결과(Outcome으로 구분)이고, 표시하지 못하면 실패 결과다.
        /// </summary>
        Awaitable<Result<AdShowResult>> ShowRewardedAsync(string placement);

        /// <summary>
        /// 진단용. 프로필의 모든 광고 제공사(초기화에 실패한 제공사 포함)의 상태를 우선순위 순서로 돌려준다.
        /// 디버그 화면에서 어느 제공사가 준비됐는지 보여 줄 때 쓴다.
        /// </summary>
        IReadOnlyList<AdProviderStatus> GetProviderStatuses(string placement);
    }

    /// <summary>광고 제공사 하나의 진단 상태.</summary>
    public readonly struct AdProviderStatus
    {
        public AdProviderStatus(string providerId, bool initialized, bool hasPlacement, bool ready)
        {
            ProviderId = providerId;
            Initialized = initialized;
            HasPlacement = hasPlacement;
            Ready = ready;
        }

        public string ProviderId { get; }

        /// <summary>초기화에 성공해 서비스가 쓰는 제공사인지.</summary>
        public bool Initialized { get; }

        /// <summary>이 광고 위치의 광고 단위 ID가 있는지.</summary>
        public bool HasPlacement { get; }

        /// <summary>이 광고 위치의 광고가 불러와져 바로 표시할 수 있는지.</summary>
        public bool Ready { get; }
    }
}
