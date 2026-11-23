using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Purchase.Fake
{
    /// <summary>
    /// 가짜 스토어의 상태. 실제 스토어처럼 앱(서비스)이 다시 만들어져도 미확정 거래가 남는다.
    /// "결제 성공 직후 앱 종료"는 서비스를 다시 만들고 복구해 재현한다.
    /// </summary>
    public static class FakeStore
    {
        private static readonly Dictionary<string, StorePurchase> s_unconfirmed = new Dictionary<string, StorePurchase>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int> s_confirmCounts = new Dictionary<string, int>(StringComparer.Ordinal);

        public static IReadOnlyCollection<StorePurchase> Unconfirmed => s_unconfirmed.Values;

        /// <summary>결제 횟수 (취소, 실패 제외).</summary>
        public static int PaidCount { get; private set; }

        public static int ConfirmCount(string transactionId) => s_confirmCounts.TryGetValue(transactionId, out var n) ? n : 0;

        internal static void AddPaid(StorePurchase purchase)
        {
            s_unconfirmed[purchase.TransactionId] = purchase;
            PaidCount++;
        }

        internal static void Confirm(string transactionId)
        {
            s_unconfirmed.Remove(transactionId);
            s_confirmCounts[transactionId] = ConfirmCount(transactionId) + 1;
        }

        /// <summary>테스트와 샘플이 스토어 상태를 지운다.</summary>
        public static void Reset()
        {
            s_unconfirmed.Clear();
            s_confirmCounts.Clear();
            PaidCount = 0;
        }
    }

    /// <summary>
    /// SDK 없이 동작하는 가짜 결제 제공사(스토어). 결제 취소, 결제 실패, 결제 성공 직후 앱 종료, 구매 확정 실패를 재현한다.
    /// </summary>
    public sealed class FakePurchaseProvider : PurchaseProviderBase
    {
        public static readonly string Id = "fake";

        private static FakePurchaseProvider s_latest;

        private static readonly IReadOnlyList<ProductInfo> s_products = new[]
        {
            new ProductInfo("gem_100", "보석 100개", "₩1,200", ProductType.Consumable),
            new ProductInfo("starter_pack", "스타터 팩 (한정)", "₩4,900", ProductType.Consumable),
            new ProductInfo("remove_ads", "광고 제거", "₩5,900", ProductType.NonConsumable),
        };

        [Preserve]
        public FakePurchaseProvider(ProviderContext context)
            : base(context)
        {
            s_latest = this;
        }

        /// <summary>가장 최근에 만들어진 인스턴스. 샘플과 디버그 패널이 실행 중에 시나리오를 바꿀 때 쓴다.</summary>
        public static FakePurchaseProvider Latest => s_latest;

        public bool FailInitialize { get; set; }

        /// <summary>사용자가 결제 창을 닫는다.</summary>
        public bool CancelPurchase { get; set; }

        /// <summary>스토어가 결제를 실패시킨다(결제 안 됨).</summary>
        public bool FailPurchase { get; set; }

        /// <summary>스토어 결제는 됐지만 결과를 받기 전에 앱이 꺼진 것처럼, 결제 결과를 돌려주지 않는다.</summary>
        public bool PaidButNoCallback { get; set; }

        /// <summary>스토어 구매 확정이 실패한다(지급은 됨).</summary>
        public bool FailConfirm { get; set; }

        public float PurchaseDelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public override IReadOnlyList<ProductInfo> Products => s_products;

        public void ResetScenario()
        {
            FailInitialize = false;
            CancelPurchase = false;
            FailPurchase = false;
            PaidButNoCallback = false;
            FailConfirm = false;
            PurchaseDelaySeconds = 0f;
        }

        public override Awaitable<Result> InitializeAsync()
        {
            return AwaitableUtil.Completed(FailInitialize
                ? Result.Fail(ErrorKind.Sdk, "Fake store initialize failure.", ProviderId, "FAKE_INIT")
                : Result.Success);
        }

        public override Awaitable<Result<StorePurchase>> PurchaseAsync(string productId, string orderId)
        {
            if (PaidButNoCallback)
            {
                FakeStore.AddPaid(NewPurchase(productId, orderId));
                return AwaitableUtil.Never<Result<StorePurchase>>();
            }

            return PurchaseAfterDelayAsync(productId, orderId);
        }

        private async Awaitable<Result<StorePurchase>> PurchaseAfterDelayAsync(string productId, string orderId)
        {
            if (PurchaseDelaySeconds > 0f) await Delay(PurchaseDelaySeconds);

            if (CancelPurchase) return Result<StorePurchase>.Fail(ErrorKind.Cancelled, "User closed the fake payment window.", ProviderId);
            if (FailPurchase) return Result<StorePurchase>.Fail(ErrorKind.Sdk, "Fake payment failure.", ProviderId, "FAKE_PAY");

            var purchase = NewPurchase(productId, orderId);
            FakeStore.AddPaid(purchase);
            return Result<StorePurchase>.Ok(purchase);
        }

        public override Awaitable<Result<IReadOnlyList<StorePurchase>>> GetUnconfirmedAsync()
        {
            IReadOnlyList<StorePurchase> list = new List<StorePurchase>(FakeStore.Unconfirmed);
            return AwaitableUtil.Completed(Result<IReadOnlyList<StorePurchase>>.Ok(list));
        }

        public override Awaitable<Result> ConfirmAsync(string transactionId)
        {
            if (FailConfirm)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, "Fake confirm failure.", ProviderId, "FAKE_CONFIRM"));
            }

            FakeStore.Confirm(transactionId);
            return AwaitableUtil.Completed(Result.Success);
        }

        private StorePurchase NewPurchase(string productId, string orderId)
        {
            var transactionId = "fake-" + Guid.NewGuid().ToString("N");
            var receipt = $"{{\"store\":\"fake\",\"productId\":\"{productId}\",\"orderId\":\"{orderId}\",\"transactionId\":\"{transactionId}\"}}";
            return new StorePurchase(transactionId, productId, receipt);
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            s_latest = null;
            ProviderRegistry.Register(PurchaseCategory.Id, Id, context => new FakePurchaseProvider(context));
        }
    }
}
