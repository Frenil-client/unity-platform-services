using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>
    /// 스토어 결제는 됐지만 아직 끝나지 않은 구매 하나. 거래 ID가 중복 방지 키다.
    /// 흐름: 스토어 결제 → (디스크 저장) → 서버 지급 확인(Granted) → 스토어 구매 확정 → 대기열에서 삭제.
    /// </summary>
    public sealed class PendingPurchase
    {
        public PendingPurchase(string transactionId, string productId, string providerId, string playerId, string orderId,
            string receipt, long createdAtTicks)
        {
            if (string.IsNullOrEmpty(transactionId)) throw new ArgumentException("Transaction id is empty.", nameof(transactionId));
            TransactionId = transactionId;
            ProductId = productId ?? string.Empty;
            ProviderId = providerId ?? string.Empty;
            PlayerId = playerId ?? string.Empty;
            OrderId = orderId ?? string.Empty;
            Receipt = receipt ?? string.Empty;
            CreatedAtTicks = createdAtTicks;
            NextAttemptTicks = createdAtTicks;
        }

        public string TransactionId { get; }

        public string ProductId { get; }

        public string ProviderId { get; }

        public string PlayerId { get; }

        /// <summary>서버가 만든 주문 ID. 한정 상품 수량 확보에 쓴다. 없으면 빈 문자열.</summary>
        public string OrderId { get; }

        /// <summary>스토어 영수증 원문. 서버 검증에 넘긴다.</summary>
        public string Receipt { get; }

        public long CreatedAtTicks { get; }

        /// <summary>서버가 지급을 확인했다. 남은 일은 스토어 구매 확정뿐이다.</summary>
        public bool Granted { get; internal set; }

        public int Attempts { get; internal set; }

        public long NextAttemptTicks { get; internal set; }

        /// <summary>자동 재시도를 다 썼다. 유저 재시도나 다음 실행(복구)까지 보내지 않는다.</summary>
        public bool AwaitingUser { get; internal set; }
    }

    public enum GrantFailure
    {
        /// <summary>응답 없음, 네트워크 오류. 같은 거래 ID로 다시 보낸다.</summary>
        Retriable = 0,

        /// <summary>서버가 거절했다(영수증 검증 실패 등). 다시 보내지 않는다.</summary>
        Rejected,
    }

    public enum GrantState
    {
        Retrying = 0,
        AwaitingUser,
        Removed,
    }

    public sealed class GrantRetryPolicy
    {
        public GrantRetryPolicy(int maxAutoAttempts = 3, double initialBackoffSeconds = 2, double backoffMultiplier = 2,
            double maxBackoffSeconds = 30)
        {
            if (maxAutoAttempts < 1) throw new ArgumentOutOfRangeException(nameof(maxAutoAttempts));
            MaxAutoAttempts = maxAutoAttempts;
            InitialBackoffSeconds = initialBackoffSeconds;
            BackoffMultiplier = backoffMultiplier;
            MaxBackoffSeconds = maxBackoffSeconds;
        }

        public static GrantRetryPolicy Default { get; } = new GrantRetryPolicy();

        public int MaxAutoAttempts { get; }

        public double InitialBackoffSeconds { get; }

        public double BackoffMultiplier { get; }

        public double MaxBackoffSeconds { get; }

        public double BackoffSeconds(int attempts)
        {
            var seconds = InitialBackoffSeconds * Math.Pow(BackoffMultiplier, Math.Max(0, attempts - 1));
            return Math.Min(seconds, MaxBackoffSeconds);
        }
    }

    /// <summary>
    /// 미지급 구매 대기열 (SPEC 6.4). 결제 결과를 디스크에 먼저 저장하고, 서버 지급 확인과 스토어 구매 확정이 모두 끝난 것만 지운다.
    /// 시간은 호출하는 쪽이 넘긴다(엔진 참조 없음).
    /// </summary>
    public sealed class PurchaseGrantQueue
    {
        private const string Header = "pending-purchases v1";
        private readonly List<PendingPurchase> _items = new List<PendingPurchase>();

        public PurchaseGrantQueue(GrantRetryPolicy policy = null)
        {
            Policy = policy ?? GrantRetryPolicy.Default;
        }

        public GrantRetryPolicy Policy { get; }

        public IReadOnlyList<PendingPurchase> Items => _items;

        public PendingPurchase Find(string transactionId)
        {
            foreach (var item in _items)
            {
                if (item.TransactionId == transactionId) return item;
            }

            return null;
        }

        /// <summary>같은 거래 ID가 이미 있으면 넣지 않고 false.</summary>
        public bool Add(PendingPurchase purchase)
        {
            if (purchase == null) throw new ArgumentNullException(nameof(purchase));
            if (Find(purchase.TransactionId) != null) return false;
            _items.Add(purchase);
            return true;
        }

        public bool Remove(string transactionId)
        {
            var item = Find(transactionId);
            return item != null && _items.Remove(item);
        }

        /// <summary>서버가 지급을 확인했다. 스토어 구매 확정이 끝날 때까지 남겨 둔다.</summary>
        public void MarkGranted(string transactionId)
        {
            var item = Find(transactionId);
            if (item == null) return;
            item.Granted = true;
            item.AwaitingUser = false;
        }

        public GrantState MarkFailed(string transactionId, GrantFailure failure, long nowTicks)
        {
            var item = Find(transactionId);
            if (item == null) return GrantState.Removed;

            if (failure == GrantFailure.Rejected)
            {
                _items.Remove(item);
                return GrantState.Removed;
            }

            item.Attempts++;
            if (item.Attempts >= Policy.MaxAutoAttempts)
            {
                item.AwaitingUser = true;
                return GrantState.AwaitingUser;
            }

            item.NextAttemptTicks = nowTicks + TimeSpan.FromSeconds(Policy.BackoffSeconds(item.Attempts)).Ticks;
            return GrantState.Retrying;
        }

        /// <summary>유저 재시도 또는 복구. 재시도 횟수를 되돌리고 지금 보낼 수 있게 한다.</summary>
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
                builder.Append(Encode(item.TransactionId)).Append('\t')
                    .Append(Encode(item.ProductId)).Append('\t')
                    .Append(Encode(item.ProviderId)).Append('\t')
                    .Append(Encode(item.PlayerId)).Append('\t')
                    .Append(Encode(item.OrderId)).Append('\t')
                    .Append(Encode(item.Receipt)).Append('\t')
                    .Append(item.CreatedAtTicks.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.Granted ? '1' : '0').Append('\t')
                    .Append(item.Attempts.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.NextAttemptTicks.ToString(CultureInfo.InvariantCulture)).Append('\t')
                    .Append(item.AwaitingUser ? '1' : '0').Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>저장된 문자열을 읽는다. 비었거나 형식이 다르면 빈 대기열, 깨진 줄은 건너뛴다.</summary>
        public static PurchaseGrantQueue Deserialize(string text, GrantRetryPolicy policy = null)
        {
            var queue = new PurchaseGrantQueue(policy);
            if (string.IsNullOrEmpty(text)) return queue;

            var lines = text.Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != Header) return queue;

            for (var i = 1; i < lines.Length; i++)
            {
                var f = lines[i].TrimEnd('\r').Split('\t');
                if (f.Length != 11) continue;
                try
                {
                    var purchase = new PendingPurchase(Decode(f[0]), Decode(f[1]), Decode(f[2]), Decode(f[3]), Decode(f[4]),
                        Decode(f[5]), long.Parse(f[6], CultureInfo.InvariantCulture))
                    {
                        Granted = f[7] == "1",
                        Attempts = int.Parse(f[8], CultureInfo.InvariantCulture),
                        NextAttemptTicks = long.Parse(f[9], CultureInfo.InvariantCulture),
                        AwaitingUser = f[10] == "1",
                    };
                    queue.Add(purchase);
                }
                catch (FormatException)
                {
                }
                catch (ArgumentException)
                {
                }
            }

            return queue;
        }

        // 영수증은 JSON 등 탭과 줄바꿈을 담을 수 있어 모든 문자열 필드를 Base64로 저장한다.
        private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));

        private static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
    }
}
