using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Purchase.WebSim
{
    /// <summary>
    /// 웹 결제 흉내 제공사 (SPEC 6.4 WebGL 흐름). 서버 주문 → 결제 페이지(새 탭) → 앱은 결과를 받지 못함 →
    /// 주문 상태 폴링(PollingSchedule) → 결제가 확인되면 지급 경로로 넘긴다. 탭으로 돌아오면 바로 한 번 조회한다.
    /// 최대 대기를 넘기면 Pending(확인 중)으로 돌려주고, 늦게 결제된 주문은 복구(GetUnconfirmedAsync)가 찾아 지급한다.
    /// 결제 페이지와 결제사 서버는 WebPaymentSim이 흉내 낸다. 실결제는 없다.
    /// </summary>
    public sealed class WebSimPurchaseProvider : PurchaseProviderBase
    {
        public static readonly string Id = "web-sim";

        /// <summary>폴링 사이에 탭 복귀를 확인하는 간격(초).</summary>
        private const float ReturnCheckSeconds = 0.25f;

        private static WebSimPurchaseProvider s_latest;

        private static readonly IReadOnlyList<ProductInfo> s_products = new[]
        {
            new ProductInfo("gem_100", "보석 100개", "₩1,200", ProductType.Consumable),
            new ProductInfo("starter_pack", "스타터 팩 (한정)", "₩4,900", ProductType.Consumable),
            new ProductInfo("remove_ads", "광고 제거", "₩5,900", ProductType.NonConsumable),
        };

        [Preserve]
        public WebSimPurchaseProvider(ProviderContext context)
            : base(context)
        {
            s_latest = this;
        }

        /// <summary>가장 최근에 만들어진 인스턴스. 샘플이 시나리오(폴링 정책)를 바꿀 때 쓴다.</summary>
        public static WebSimPurchaseProvider Latest => s_latest;

        public PollingPolicy Policy { get; set; } = PollingPolicy.Default;

        public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        /// <summary>마지막 결제에서 주문 상태를 조회한 횟수.</summary>
        public int LastPollCount { get; private set; }

        /// <summary>마지막 결제가 탭 복귀로 바로 조회했는가.</summary>
        public bool LastReturned { get; private set; }

        public override IReadOnlyList<ProductInfo> Products => s_products;

        public override Awaitable<Result> InitializeAsync() => AwaitableUtil.Completed(Result.Success);

        public override async Awaitable<Result<StorePurchase>> PurchaseAsync(string productId, string orderId)
        {
            if (string.IsNullOrEmpty(orderId))
            {
                return Result<StorePurchase>.Fail(ErrorKind.Backend, "Web payment needs a server order id.", ProviderId);
            }

            var now = UtcNow();
            WebPaymentSim.Open(orderId, productId, now);
            var schedule = new PollingSchedule(now.Ticks, Policy);
            LastPollCount = 0;
            LastReturned = false;

            while (true)
            {
                now = UtcNow();
                if (!LastReturned && WebPaymentSim.HasReturned(orderId, now))
                {
                    LastReturned = true;
                    schedule.OnResumed(now.Ticks);
                }

                var decision = schedule.Next(now.Ticks);
                switch (decision.Action)
                {
                    case PollAction.GiveUp:
                        return Result<StorePurchase>.Fail(new ServiceError(ErrorKind.Pending,
                            $"Web payment not confirmed in {Policy.MaxWaitSeconds:0.#}s. It will be granted when the payment is confirmed.",
                            ProviderId, "WEB_TIMEOUT"));

                    case PollAction.PollNow:
                        var state = WebPaymentSim.Query(orderId, now);
                        schedule.OnPolled(now.Ticks);
                        LastPollCount++;
                        if (state == WebOrderState.Paid)
                        {
                            var order = Find(orderId);
                            return Result<StorePurchase>.Ok(new StorePurchase(order.TransactionId, order.ProductId, order.Receipt));
                        }

                        if (state == WebOrderState.Cancelled)
                        {
                            return Result<StorePurchase>.Fail(ErrorKind.Cancelled, "User closed the web payment page.", ProviderId);
                        }

                        if (state == null)
                        {
                            return Result<StorePurchase>.Fail(ErrorKind.Backend, $"Unknown web order '{orderId}'.", ProviderId, "WEB_NO_ORDER");
                        }

                        break;

                    default:
                        var seconds = TimeSpan.FromTicks(decision.WaitUntilTicks - now.Ticks).TotalSeconds;
                        await Delay((float)Math.Max(0.0, Math.Min(seconds, ReturnCheckSeconds)));
                        break;
                }
            }
        }

        public override Awaitable<Result<IReadOnlyList<StorePurchase>>> GetUnconfirmedAsync()
        {
            var list = new List<StorePurchase>();
            foreach (var order in WebPaymentSim.PaidUnconfirmed(UtcNow()))
            {
                list.Add(new StorePurchase(order.TransactionId, order.ProductId, order.Receipt));
            }

            return AwaitableUtil.Completed(Result<IReadOnlyList<StorePurchase>>.Ok(list));
        }

        public override Awaitable<Result> ConfirmAsync(string transactionId)
        {
            return AwaitableUtil.Completed(WebPaymentSim.Confirm(transactionId)
                ? Result.Success
                : Result.Fail(ErrorKind.Sdk, $"Web order for '{transactionId}' is not paid.", ProviderId, "WEB_CONFIRM"));
        }

        private static WebOrder Find(string orderId)
        {
            foreach (var order in WebPaymentSim.Orders)
            {
                if (order.OrderId == orderId) return order;
            }

            return null;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            s_latest = null;
            ProviderRegistry.Register(PurchaseCategory.Id, Id, context => new WebSimPurchaseProvider(context));
        }
    }
}
