using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Ads;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Ads
{
    /// <summary>
    /// 프로세스 안에서 도는 가짜 광고 보상 서버 (SPEC 7.1의 광고 부분).
    /// 시청 ID로 한 번만 지급하고(멱등), 같은 요청이 다시 오면 "이미 지급됨"과 지급 내역을 돌려준다.
    /// 처리 전 실패, 응답 유실(처리는 하고 응답만 안 줌), 응답 지연, 일일 한도, 전부 거절을 주입할 수 있다.
    /// 실제 서버 구현이 아니다. 클라이언트의 재시도와 중복 방지 흐름을 확인하는 용도다.
    /// </summary>
    public sealed class FakeAdRewardBackend : IAdRewardBackend
    {
        private readonly Dictionary<string, AdRewardGrant> _granted = new Dictionary<string, AdRewardGrant>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _grantedPerPlayer = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>지급 한 건의 보상량.</summary>
        public int RewardAmount { get; set; } = 100;

        /// <summary>사용자별 지급 한도. 0이면 제한 없음. 넘으면 Backend 오류로 거절한다.</summary>
        public int DailyLimitPerPlayer { get; set; }

        /// <summary>모든 요청을 Backend 오류로 거절한다.</summary>
        public bool RejectAll { get; set; }

        /// <summary>다음 N번 요청은 처리하지 않고 Network 오류를 돌려준다.</summary>
        public int FailBeforeProcessCount { get; set; }

        /// <summary>다음 N번 요청은 지급은 하고 응답을 돌려주지 않는다 (클라이언트는 시간 초과).</summary>
        public int LoseResponseCount { get; set; }

        /// <summary>응답 지연(초).</summary>
        public float ResponseDelaySeconds { get; set; }

        /// <summary>지연 함수. 테스트는 AwaitableUtil.ImmediateDelay로 바꾼다.</summary>
        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        /// <summary>받은 요청 수(재시도 포함).</summary>
        public int RequestCount { get; private set; }

        /// <summary>실제로 지급한 수. 중복 지급이 없으면 시청 수와 같다.</summary>
        public int GrantCount => _granted.Count;

        public bool IsGranted(string watchId) => _granted.ContainsKey(watchId);

        /// <summary>주입한 실패와 지연, 한도를 끈다. 지급 기록(서버 상태)은 그대로 둔다.</summary>
        public void ResetScenario()
        {
            RejectAll = false;
            DailyLimitPerPlayer = 0;
            FailBeforeProcessCount = 0;
            LoseResponseCount = 0;
            ResponseDelaySeconds = 0f;
        }

        /// <summary>서버 상태를 지운다. 앱 재시작 시나리오에서는 지우지 않아야 서버가 살아 있는 상황이 된다.</summary>
        public void ResetServerState()
        {
            _granted.Clear();
            _grantedPerPlayer.Clear();
            RequestCount = 0;
        }

        public Awaitable<Result<AdRewardGrant>> GrantAsync(AdRewardClaim claim)
        {
            if (claim == null) throw new ArgumentNullException(nameof(claim));
            RequestCount++;

            if (FailBeforeProcessCount > 0)
            {
                FailBeforeProcessCount--;
                return Respond(Result<AdRewardGrant>.Fail(ErrorKind.Network, "Fake server unreachable."));
            }

            var result = Process(claim);

            if (LoseResponseCount > 0 && result.IsSuccess)
            {
                LoseResponseCount--;
                return AwaitableUtil.Never<Result<AdRewardGrant>>();
            }

            return Respond(result);
        }

        private Result<AdRewardGrant> Process(AdRewardClaim claim)
        {
            if (_granted.TryGetValue(claim.WatchId, out var previous))
            {
                return Result<AdRewardGrant>.Ok(new AdRewardGrant(previous.WatchId, previous.Placement, previous.Amount, true));
            }

            if (RejectAll)
            {
                return Result<AdRewardGrant>.Fail(ErrorKind.Backend, "Fake server rejected the reward.", null, "REJECTED");
            }

            _grantedPerPlayer.TryGetValue(claim.PlayerId ?? string.Empty, out var count);
            if (DailyLimitPerPlayer > 0 && count >= DailyLimitPerPlayer)
            {
                return Result<AdRewardGrant>.Fail(ErrorKind.Backend, "Daily ad reward limit reached.", null, "DAILY_LIMIT");
            }

            var grant = new AdRewardGrant(claim.WatchId, claim.Placement, RewardAmount, false);
            _granted[claim.WatchId] = grant;
            _grantedPerPlayer[claim.PlayerId ?? string.Empty] = count + 1;
            return Result<AdRewardGrant>.Ok(grant);
        }

        private Awaitable<Result<AdRewardGrant>> Respond(Result<AdRewardGrant> result)
        {
            if (ResponseDelaySeconds <= 0f) return AwaitableUtil.Completed(result);
            return RespondLaterAsync(result);
        }

        private async Awaitable<Result<AdRewardGrant>> RespondLaterAsync(Result<AdRewardGrant> result)
        {
            await Delay(ResponseDelaySeconds);
            return result;
        }
    }
}
