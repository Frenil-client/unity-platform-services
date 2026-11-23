using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices.Purchase.WebSim
{
    public enum WebOrderState
    {
        /// <summary>결제 페이지가 열려 있다. 아직 결제하지 않았다.</summary>
        Open = 0,

        /// <summary>결제사가 결제를 확인했다. 아직 게임 지급 전(구매 확정 전)이다.</summary>
        Paid,

        /// <summary>결제하지 않고 페이지를 닫았다.</summary>
        Cancelled,

        /// <summary>게임이 지급을 마치고 구매 확정했다.</summary>
        Confirmed,
    }

    /// <summary>결제사 쪽 주문 하나.</summary>
    public sealed class WebOrder
    {
        internal WebOrder(string orderId, string productId, DateTime openedAt)
        {
            OrderId = orderId;
            ProductId = productId;
            OpenedAt = openedAt;
            TransactionId = "web-" + orderId;
        }

        public string OrderId { get; }

        public string ProductId { get; }

        public string TransactionId { get; }

        public DateTime OpenedAt { get; }

        public WebOrderState State { get; internal set; }

        /// <summary>이 시각에 사용자가 결제한다. null이면 결제하지 않는다.</summary>
        internal DateTime? PayAt;

        /// <summary>이 시각에 사용자가 결제하지 않고 페이지를 닫는다. null이면 닫지 않는다.</summary>
        internal DateTime? CloseAt;

        /// <summary>이 시각에 사용자가 게임 탭으로 돌아온다. null이면 돌아오지 않는다(탭을 열어 둔 채).</summary>
        internal DateTime? ReturnAt;

        public string Receipt =>
            $"{{\"store\":\"web-sim\",\"productId\":\"{ProductId}\",\"orderId\":\"{OrderId}\",\"transactionId\":\"{TransactionId}\"}}";
    }

    /// <summary>
    /// 웹 결제 흉내의 결제 페이지와 결제사 서버 (SPEC 6.4 WebGL 흐름). 실결제는 없다.
    /// 게임은 결제 페이지의 결과를 받지 못하고, 주문 상태 조회(폴링)로만 결과를 안다.
    /// 시각을 넘겨받아 상태를 바꾸므로(시간이 되면 결제, 닫힘, 탭 복귀) 테스트는 시계를 직접 움직인다.
    /// 앱(서비스)이 다시 만들어져도 주문은 남는다(결제사 서버는 살아 있다).
    /// </summary>
    public static class WebPaymentSim
    {
        private static readonly Dictionary<string, WebOrder> s_orders = new Dictionary<string, WebOrder>(StringComparer.Ordinal);

        /// <summary>다음에 여는 결제 페이지: 이 초 뒤에 결제한다. 0보다 작으면 결제하지 않는다.</summary>
        public static float PayAfterSeconds { get; set; } = 3f;

        /// <summary>다음에 여는 결제 페이지: 결제한 뒤 바로 게임 탭으로 돌아온다. false면 탭을 열어 둔 채 돌아오지 않는다.</summary>
        public static bool ReturnAfterPay { get; set; } = true;

        /// <summary>다음에 여는 결제 페이지: 이 초 뒤에 결제하지 않고 닫고 돌아온다. 0보다 작으면 닫지 않는다.</summary>
        public static float CloseAfterSeconds { get; set; } = -1f;

        /// <summary>결제 페이지를 연 횟수.</summary>
        public static int OpenCount { get; private set; }

        /// <summary>주문 상태 조회(폴링) 횟수.</summary>
        public static int QueryCount { get; private set; }

        public static IReadOnlyCollection<WebOrder> Orders => s_orders.Values;

        public static int OpenOrderCount => CountState(WebOrderState.Open, DateTime.UtcNow);

        public static int PaidUnconfirmedCount => CountState(WebOrderState.Paid, DateTime.UtcNow);

        /// <summary>결제 페이지를 연다(WebGL에서는 새 탭). 페이지 동작은 지금 설정을 따른다.</summary>
        public static WebOrder Open(string orderId, string productId, DateTime now)
        {
            var order = new WebOrder(orderId, productId, now);
            if (CloseAfterSeconds >= 0)
            {
                order.CloseAt = now.AddSeconds(CloseAfterSeconds);
                order.ReturnAt = order.CloseAt;
            }
            else if (PayAfterSeconds >= 0)
            {
                order.PayAt = now.AddSeconds(PayAfterSeconds);
                if (ReturnAfterPay) order.ReturnAt = order.PayAt;
            }

            s_orders[orderId] = order;
            OpenCount++;
            return order;
        }

        /// <summary>결제사 서버에 주문 상태를 묻는다. 없는 주문이면 null.</summary>
        public static WebOrderState? Query(string orderId, DateTime now)
        {
            QueryCount++;
            if (!s_orders.TryGetValue(orderId, out var order)) return null;
            Advance(order, now);
            return order.State;
        }

        /// <summary>사용자가 게임 탭으로 돌아왔는가(WebGL의 탭 활성화). 돌아오면 게임은 바로 한 번 조회한다.</summary>
        public static bool HasReturned(string orderId, DateTime now)
        {
            return s_orders.TryGetValue(orderId, out var order) && order.ReturnAt.HasValue && now >= order.ReturnAt.Value;
        }

        /// <summary>결제 페이지에서 지금 결제한다(시연에서 직접 누르는 결제 버튼). 이미 결제·취소된 주문은 그대로 둔다.</summary>
        public static bool Pay(string orderId, DateTime now)
        {
            if (!s_orders.TryGetValue(orderId, out var order)) return false;
            Advance(order, now);
            if (order.State != WebOrderState.Open) return false;
            order.State = WebOrderState.Paid;
            return true;
        }

        /// <summary>결제는 됐지만 구매 확정되지 않은 주문. 복구가 지급 경로에 넣는다.</summary>
        public static List<WebOrder> PaidUnconfirmed(DateTime now)
        {
            var list = new List<WebOrder>();
            foreach (var order in s_orders.Values)
            {
                Advance(order, now);
                if (order.State == WebOrderState.Paid) list.Add(order);
            }

            return list;
        }

        public static bool Confirm(string transactionId)
        {
            foreach (var order in s_orders.Values)
            {
                if (order.TransactionId != transactionId) continue;
                if (order.State != WebOrderState.Paid && order.State != WebOrderState.Confirmed) return false;
                order.State = WebOrderState.Confirmed;
                return true;
            }

            return false;
        }

        /// <summary>결제 페이지 동작을 기본값(3초 뒤 결제하고 돌아옴)으로 돌린다. 주문은 지우지 않는다.</summary>
        public static void ResetScenario()
        {
            PayAfterSeconds = 3f;
            ReturnAfterPay = true;
            CloseAfterSeconds = -1f;
        }

        /// <summary>테스트와 샘플이 결제사 상태를 지운다.</summary>
        public static void Reset()
        {
            s_orders.Clear();
            OpenCount = 0;
            QueryCount = 0;
            ResetScenario();
        }

        private static void Advance(WebOrder order, DateTime now)
        {
            if (order.State != WebOrderState.Open) return;
            if (order.CloseAt.HasValue && now >= order.CloseAt.Value) order.State = WebOrderState.Cancelled;
            else if (order.PayAt.HasValue && now >= order.PayAt.Value) order.State = WebOrderState.Paid;
        }

        private static int CountState(WebOrderState state, DateTime now)
        {
            var count = 0;
            foreach (var order in s_orders.Values)
            {
                Advance(order, now);
                if (order.State == state) count++;
            }

            return count;
        }
    }
}
