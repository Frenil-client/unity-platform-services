using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Purchase;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Purchase
{
    /// <summary>
    /// 프로세스 안에서 도는 가짜 결제 서버 (SPEC 7.1의 결제 부분).
    /// - 주문 생성 때 한정 상품의 남은 수량을 검사하고 확보한다.
    /// - 거래 ID로 한 번만 지급하고, 같은 요청이 다시 오면 "이미 지급됨"과 지급 내역을 돌려준다(멱등).
    /// - 처리 전 실패, 응답 유실(처리는 하고 응답만 안 줌), 응답 지연, 영수증 검증 실패를 주입할 수 있다.
    /// 실제 서버 구현이 아니다. 클라이언트의 재시도, 대기열, 복구, 중복 방지 흐름을 확인하는 용도다.
    /// </summary>
    public sealed class FakePurchaseBackend : IPurchaseBackend
    {
        private readonly Dictionary<string, int> _stock = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, PurchaseGrant> _granted = new Dictionary<string, PurchaseGrant>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _grantedPerProduct = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _orderSequence;

        /// <summary>다음 N번 지급 요청은 처리하지 않고 Network 오류.</summary>
        public int FailBeforeProcessCount { get; set; }

        /// <summary>다음 N번 지급 요청은 지급은 하고 응답을 돌려주지 않는다.</summary>
        public int LoseResponseCount { get; set; }

        /// <summary>영수증 검증 실패로 거절한다 (Backend, INVALID_RECEIPT).</summary>
        public bool RejectReceipts { get; set; }

        /// <summary>다음 N번 주문 생성은 Network 오류.</summary>
        public int FailOrderCount { get; set; }

        public float ResponseDelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public int OrderRequestCount { get; private set; }

        public int GrantRequestCount { get; private set; }

        /// <summary>실제로 지급한 수. 중복 지급이 없으면 결제 수와 같다.</summary>
        public int GrantCount => _granted.Count;

        public int GrantCountOf(string productId) => _grantedPerProduct.TryGetValue(productId, out var n) ? n : 0;

        public bool IsGranted(string transactionId) => _granted.ContainsKey(transactionId);

        /// <summary>한정 상품 수량. 설정하지 않은 상품은 무제한.</summary>
        public void SetStock(string productId, int remaining) => _stock[productId] = remaining;

        public int RemainingStock(string productId) => _stock.TryGetValue(productId, out var n) ? n : int.MaxValue;

        public void ResetScenario()
        {
            FailBeforeProcessCount = 0;
            LoseResponseCount = 0;
            RejectReceipts = false;
            FailOrderCount = 0;
            ResponseDelaySeconds = 0f;
        }

        /// <summary>서버 상태(지급 기록, 수량)를 지운다. 앱 재시작 시나리오에서는 지우지 않는다.</summary>
        public void ResetServerState()
        {
            _stock.Clear();
            _granted.Clear();
            _grantedPerProduct.Clear();
            OrderRequestCount = 0;
            GrantRequestCount = 0;
        }

        public Awaitable<Result<PurchaseOrder>> CreateOrderAsync(string productId, string playerId)
        {
            OrderRequestCount++;

            if (FailOrderCount > 0)
            {
                FailOrderCount--;
                return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Network, "Fake server unreachable."));
            }

            if (_stock.TryGetValue(productId, out var remaining))
            {
                if (remaining <= 0)
                {
                    return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Backend, $"'{productId}' is sold out.", null, "SOLD_OUT"));
                }

                // 주문을 만드는 시점에 수량을 확보한다. 같은 상품을 여러 번 동시에 주문해도 수량을 넘지 않는다.
                _stock[productId] = remaining - 1;
            }

            _orderSequence++;
            return Respond(Result<PurchaseOrder>.Ok(new PurchaseOrder($"order-{_orderSequence}", productId)));
        }

        public Awaitable<Result<PurchaseGrant>> GrantAsync(PurchaseGrantRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            GrantRequestCount++;

            if (FailBeforeProcessCount > 0)
            {
                FailBeforeProcessCount--;
                return Respond(Result<PurchaseGrant>.Fail(ErrorKind.Network, "Fake server unreachable."));
            }

            var result = Process(request);

            if (LoseResponseCount > 0 && result.IsSuccess)
            {
                LoseResponseCount--;
                return AwaitableUtil.Never<Result<PurchaseGrant>>();
            }

            return Respond(result);
        }

        private Result<PurchaseGrant> Process(PurchaseGrantRequest request)
        {
            if (_granted.TryGetValue(request.TransactionId, out var previous))
            {
                return Result<PurchaseGrant>.Ok(new PurchaseGrant(previous.TransactionId, previous.ProductId, true));
            }

            // 가짜 영수증 검증: 영수증에 거래 ID가 들어 있어야 한다.
            if (RejectReceipts || string.IsNullOrEmpty(request.Receipt) || !request.Receipt.Contains(request.TransactionId))
            {
                return Result<PurchaseGrant>.Fail(ErrorKind.Backend, "Receipt verification failed.", null, "INVALID_RECEIPT");
            }

            var grant = new PurchaseGrant(request.TransactionId, request.ProductId, false);
            _granted[request.TransactionId] = grant;
            _grantedPerProduct.TryGetValue(request.ProductId, out var count);
            _grantedPerProduct[request.ProductId] = count + 1;
            return Result<PurchaseGrant>.Ok(grant);
        }

        private Awaitable<Result<T>> Respond<T>(Result<T> result)
        {
            if (ResponseDelaySeconds <= 0f) return AwaitableUtil.Completed(result);
            return RespondLaterAsync(result);
        }

        private async Awaitable<Result<T>> RespondLaterAsync<T>(Result<T> result)
        {
            await Delay(ResponseDelaySeconds);
            return result;
        }
    }
}
