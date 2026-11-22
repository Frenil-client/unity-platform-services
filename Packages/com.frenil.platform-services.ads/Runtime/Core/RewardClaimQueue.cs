using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>서버에 보낼 광고 보상 요청 하나. 시청 ID가 중복 방지 키다.</summary>
    public sealed class RewardClaim
    {
        public RewardClaim(string watchId, string placement, string providerId, string playerId, long createdAtTicks)
        {
            if (string.IsNullOrEmpty(watchId)) throw new ArgumentException("Watch id is empty.", nameof(watchId));
            WatchId = watchId;
            Placement = placement ?? string.Empty;
            ProviderId = providerId ?? string.Empty;
            PlayerId = playerId ?? string.Empty;
            CreatedAtTicks = createdAtTicks;
            NextAttemptTicks = createdAtTicks;
        }

        public string WatchId { get; }

        public string Placement { get; }

        public string ProviderId { get; }

        public string PlayerId { get; }

        public long CreatedAtTicks { get; }

        /// <summary>자동 재시도에서 실패한 횟수. 유저가 재시도를 고르면 0으로 돌아간다.</summary>
        public int Attempts { get; internal set; }

        public long NextAttemptTicks { get; internal set; }

        /// <summary>자동 재시도를 다 썼다. 유저 재시도나 다음 실행 때까지 보내지 않는다.</summary>
        public bool AwaitingUser { get; internal set; }
    }

    public enum ClaimFailure
    {
        /// <summary>응답 없음, 네트워크 오류. 같은 시청 ID로 다시 보낸다.</summary>
        Retriable = 0,

        /// <summary>서버가 거절했다(한도 초과 등). 다시 보내지 않고 대기열에서 뺀다.</summary>
        Rejected,
    }

    public enum ClaimState
    {
        /// <summary>대기 시간 뒤 자동으로 다시 보낸다.</summary>
        Retrying = 0,

        /// <summary>자동 재시도를 다 써서 유저 재시도나 다음 실행을 기다린다.</summary>
        AwaitingUser,

        /// <summary>대기열에서 빠졌다.</summary>
        Removed,
    }

    public sealed class RewardClaimPolicy
    {
        public RewardClaimPolicy(int maxAutoAttempts = 3, double initialBackoffSeconds = 2, double backoffMultiplier = 2,
            double maxBackoffSeconds = 30)
        {
            if (maxAutoAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maxAutoAttempts));
            MaxAutoAttempts = maxAutoAttempts;
            InitialBackoffSeconds = initialBackoffSeconds;
            BackoffMultiplier = backoffMultiplier;
            MaxBackoffSeconds = maxBackoffSeconds;
        }

        public static RewardClaimPolicy Default { get; } = new RewardClaimPolicy();

        public int MaxAutoAttempts { get; }

        public double InitialBackoffSeconds { get; }

        public double BackoffMultiplier { get; }

        public double MaxBackoffSeconds { get; }

        /// <summary>attempts번 실패한 뒤 다음 시도까지 기다릴 시간.</summary>
        public double BackoffSeconds(int attempts)
        {
            var seconds = InitialBackoffSeconds * Math.Pow(BackoffMultiplier, Math.Max(0, attempts - 1));
            return Math.Min(seconds, MaxBackoffSeconds);
        }
    }

    /// <summary>
    /// 광고 보상 요청 대기열 (SPEC 6.3). 서버가 지급을 확인한 요청만 빠진다.
    /// 시간은 호출하는 쪽이 넘긴다(엔진 참조 없음). 문자열로 저장하고 읽어 앱 재시작 뒤에도 이어서 보낸다.
    /// </summary>
    public sealed class RewardClaimQueue
    {
        private const string Header = "reward-claims v1";
        private readonly List<RewardClaim> _items = new List<RewardClaim>();

        public RewardClaimQueue(RewardClaimPolicy policy = null)
        {
            Policy = policy ?? RewardClaimPolicy.Default;
        }

        public RewardClaimPolicy Policy { get; }

        public IReadOnlyList<RewardClaim> Items => _items;

        public RewardClaim Find(string watchId)
        {
            foreach (var item in _items)
            {
                if (item.WatchId == watchId) return item;
            }

            return null;
        }

        public bool Contains(string watchId) => Find(watchId) != null;

        /// <summary>같은 시청 ID가 이미 있으면 넣지 않고 false.</summary>
        public bool Add(RewardClaim claim)
        {
            if (claim == null) throw new ArgumentNullException(nameof(claim));
            if (Contains(claim.WatchId)) return false;
            _items.Add(claim);
            return true;
        }

        public bool Remove(string watchId)
        {
            var item = Find(watchId);
            return item != null && _items.Remove(item);
        }

        /// <summary>지금 보낼 차례인 요청. 없으면 null.</summary>
        public RewardClaim NextDue(long nowTicks)
        {
            foreach (var item in _items)
            {
                if (!item.AwaitingUser && item.NextAttemptTicks <= nowTicks) return item;
            }

            return null;
        }

        public ClaimState MarkFailed(string watchId, ClaimFailure failure, long nowTicks)
        {
            var item = Find(watchId);
            if (item == null) return ClaimState.Removed;

            if (failure == ClaimFailure.Rejected)
            {
                _items.Remove(item);
                return ClaimState.Removed;
            }

            item.Attempts++;
            if (item.Attempts >= Policy.MaxAutoAttempts)
            {
                item.AwaitingUser = true;
                return ClaimState.AwaitingUser;
            }

            item.NextAttemptTicks = nowTicks + TimeSpan.FromSeconds(Policy.BackoffSeconds(item.Attempts)).Ticks;
            return ClaimState.Retrying;
        }

        /// <summary>유저가 재시도를 골랐거나 앱을 다시 시작했다. 모든 요청의 재시도 횟수를 되돌리고 지금 보낼 수 있게 한다.</summary>
        public void ResumeAll(long nowTicks)
        {
            foreach (var item in _items)
            {
                item.Attempts = 0;
                item.AwaitingUser = false;
                item.NextAttemptTicks = nowTicks;
            }
        }

        public string Serialize()
        {
            var builder = new StringBuilder();
            builder.Append(Header).Append('\n');
            foreach (var item in _items)
            {
                builder.Append(Clean(item.WatchId)).Append('\t')
                    .Append(Clean(item.Placement)).Append('\t')
                    .Append(Clean(item.ProviderId)).Append('\t')
                    .Append(Clean(item.PlayerId)).Append('\t')
                    .Append(item.CreatedAtTicks.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.Attempts.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.NextAttemptTicks.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.AwaitingUser ? '1' : '0').Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>저장된 문자열을 읽는다. 비었거나 형식이 다르면 빈 대기열, 깨진 줄은 건너뛴다.</summary>
        public static RewardClaimQueue Deserialize(string text, RewardClaimPolicy policy = null)
        {
            var queue = new RewardClaimQueue(policy);
            if (string.IsNullOrEmpty(text)) return queue;

            var lines = text.Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != Header) return queue;

            for (var i = 1; i < lines.Length; i++)
            {
                var fields = lines[i].TrimEnd('\r').Split('\t');
                if (fields.Length != 8 || string.IsNullOrEmpty(fields[0])) continue;
                if (!long.TryParse(fields[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var created)) continue;
                if (!int.TryParse(fields[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var attempts)) continue;
                if (!long.TryParse(fields[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out var next)) continue;

                var claim = new RewardClaim(fields[0], fields[1], fields[2], fields[3], created)
                {
                    Attempts = attempts,
                    NextAttemptTicks = next,
                    AwaitingUser = fields[7] == "1",
                };
                queue.Add(claim);
            }

            return queue;
        }

        private static string Clean(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
        }
    }
}
