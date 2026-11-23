using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Achievements
{
    /// <summary>
    /// 업적 서비스 (SPEC 6.6). 기기 기록에 먼저 남기고 플랫폼에 반영한다. 반영하지 못하면(오프라인) 다음 동기화 때 다시 보낸다.
    /// 달성은 한 번뿐이고 진행도는 줄지 않는다. Android, WebGL은 제공사가 없어 IsSupported가 false다.
    /// </summary>
    public interface IAchievementService : IPlatformService
    {
        /// <summary>정의 순서의 지금 상태. 초기화 전이면 비어 있다.</summary>
        IReadOnlyList<AchievementState> All { get; }

        /// <summary>달성한다. 이미 달성이면 아무것도 하지 않고 성공. 정의에 없으면 Sdk(ACH_UNKNOWN).</summary>
        Awaitable<Result<AchievementState>> UnlockAsync(string id);

        /// <summary>진행도를 보고한다. 낮은 값은 무시하고 목표에 닿으면 달성.</summary>
        Awaitable<Result<AchievementState>> ReportProgressAsync(string id, int progress);

        Awaitable<Result<AchievementState>> IncrementAsync(string id, int delta = 1);

        /// <summary>반영하지 못한 업적을 다시 보낸다. 보낸 수.</summary>
        Awaitable<int> SyncAsync();

        int PendingCount { get; }

        /// <summary>모두 초기화. 개발 빌드에서만 된다.</summary>
        Awaitable<Result> ResetAllAsync();

        /// <summary>이 기기에서 달성했다(한 번). 다른 기기 달성을 받은 것은 알리지 않는다.</summary>
        event Action<AchievementState> Unlocked;
    }
}
