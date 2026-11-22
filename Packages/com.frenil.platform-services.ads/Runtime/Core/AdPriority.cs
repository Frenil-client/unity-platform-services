using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>우선순위 대체 규칙 (SPEC 6.3). 엔진 참조 없이 테스트한다.</summary>
    public static class AdPriority
    {
        /// <summary>
        /// 우선순위 순서의 준비 여부에서, 아직 시도하지 않은 첫 준비된 제공사의 위치를 고른다. 없으면 -1.
        /// </summary>
        public static int PickNext(IReadOnlyList<bool> ready, ICollection<int> tried)
        {
            if (ready == null) throw new ArgumentNullException(nameof(ready));

            for (var i = 0; i < ready.Count; i++)
            {
                if (!ready[i]) continue;
                if (tried != null && tried.Contains(i)) continue;
                return i;
            }

            return -1;
        }
    }

    /// <summary>시청 ID. 서버 중복 지급 방지 키로 쓴다.</summary>
    public static class AdWatchId
    {
        public static string Create(string providerId, string sdkToken)
        {
            if (string.IsNullOrEmpty(providerId)) throw new ArgumentException("Provider id is empty.", nameof(providerId));
            if (string.IsNullOrEmpty(sdkToken)) throw new ArgumentException("SDK token is empty.", nameof(sdkToken));
            return providerId + ":" + sdkToken;
        }
    }
}
