using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Scripting;
using IapProduct = UnityEngine.Purchasing.Product;
using IapProductType = UnityEngine.Purchasing.ProductType;

namespace Frenil.PlatformServices.Purchase.UnityIap
{
    /// <summary>
    /// Unity IAP 5.x(StoreController) 결제 어댑터. Android는 Google Play, 에디터는 Unity IAP의 가짜 스토어 창을 쓴다.
    /// 구매 확정(ConfirmPurchase)은 서버가 지급을 확인한 뒤 서비스가 ConfirmAsync로 부른다. 어댑터가 먼저 확정하지 않는다.
    /// 앱이 꺼져 남은 거래는 FetchPurchases의 PendingOrders로 돌려주고, 서비스의 복구가 같은 지급 경로로 처리한다.
    /// </summary>
    public sealed class UnityIapPurchaseProvider : PurchaseProviderBase
    {
        public static readonly string Id = "unity-iap";

        private readonly UnityIapSettings _settings;
        private readonly Dictionary<string, PendingOrder> _pending = new Dictionary<string, PendingOrder>(StringComparer.Ordinal);
        private readonly Dictionary<string, AwaitableCompletionSource<Result>> _confirming =
            new Dictionary<string, AwaitableCompletionSource<Result>>(StringComparer.Ordinal);

        private StoreController _store;
        private List<ProductInfo> _products = new List<ProductInfo>();
        private AwaitableCompletionSource<Result> _productsFetch;
        private AwaitableCompletionSource<Result<IReadOnlyList<StorePurchase>>> _purchasesFetch;
        private AwaitableCompletionSource<Result<StorePurchase>> _purchase;
        private string _purchaseProductId;

        [Preserve]
        public UnityIapPurchaseProvider(ProviderContext context)
            : base(context)
        {
            _settings = context.GetSettings<UnityIapSettings>();
        }

        public override IReadOnlyList<ProductInfo> Products => _products;

        public override async Awaitable<Result> InitializeAsync()
        {
            if (_settings == null)
            {
                return Result.Fail(ErrorKind.NotSupported, "UnityIapSettings is not linked in the profile.", ProviderId);
            }

            var definitions = BuildDefinitions();
            if (definitions.Count == 0)
            {
                return Result.Fail(ErrorKind.NotSupported, "UnityIapSettings has no products.", ProviderId);
            }

            if (_store == null)
            {
                _store = UnityIAPServices.StoreController();
                // 앱이 꺼져 남은 거래는 GetUnconfirmedAsync가 직접 가져온다. 자동으로 OnPurchasePending에 다시 흘리지 않는다.
                _store.ProcessPendingOrdersOnPurchasesFetched(false);
                _store.OnProductsFetched += OnProductsFetched;
                _store.OnProductsFetchFailed += OnProductsFetchFailed;
                _store.OnPurchasePending += OnPurchasePending;
                _store.OnPurchaseFailed += OnPurchaseFailed;
                _store.OnPurchaseDeferred += OnPurchaseDeferred;
                _store.OnPurchaseConfirmed += OnPurchaseConfirmed;
                _store.OnPurchasesFetched += OnPurchasesFetched;
                _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            }

            var connected = await AwaitableUtil.WithTimeout(ConnectAsync(), _settings.TimeoutSeconds,
                () => Result.Fail(ErrorKind.Network, "Unity IAP store connection timed out.", ProviderId, "TIMEOUT"));
            if (!connected.IsSuccess) return connected;

            _productsFetch = new AwaitableCompletionSource<Result>();
            var fetch = _productsFetch.Awaitable;
            _store.FetchProducts(definitions);
            return await AwaitableUtil.WithTimeout(fetch, _settings.TimeoutSeconds,
                () => Result.Fail(ErrorKind.Network, "Unity IAP product fetch timed out.", ProviderId, "TIMEOUT"));
        }

        public override Awaitable<Result<StorePurchase>> PurchaseAsync(string productId, string orderId)
        {
            if (_store == null)
            {
                return AwaitableUtil.Completed(Result<StorePurchase>.Fail(ErrorKind.NotReady, "Unity IAP is not initialized.", ProviderId));
            }

            var product = _store.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                return AwaitableUtil.Completed(Result<StorePurchase>.Fail(ErrorKind.NotSupported,
                    $"Product '{productId}' is not available in the store.", ProviderId, "PRODUCT_UNAVAILABLE"));
            }

            if (_purchase != null)
            {
                return AwaitableUtil.Completed(Result<StorePurchase>.Fail(ErrorKind.NotReady, "Another store purchase is in progress.", ProviderId));
            }

            // orderId는 서버 주문과 영수증을 잇는 값이다. Google Play의 obfuscated ID 연동은 매뉴얼의 '서버 검증'을 본다.
            _purchase = new AwaitableCompletionSource<Result<StorePurchase>>();
            _purchaseProductId = productId;
            var awaitable = _purchase.Awaitable;
            try
            {
                _store.PurchaseProduct(product);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Sdk, e.Message, ProviderId));
            }

            return awaitable;
        }

        public override Awaitable<Result<IReadOnlyList<StorePurchase>>> GetUnconfirmedAsync()
        {
            if (_store == null)
            {
                return AwaitableUtil.Completed(Result<IReadOnlyList<StorePurchase>>.Fail(ErrorKind.NotReady,
                    "Unity IAP is not initialized.", ProviderId));
            }

            if (_purchasesFetch != null) return _purchasesFetch.Awaitable;

            _purchasesFetch = new AwaitableCompletionSource<Result<IReadOnlyList<StorePurchase>>>();
            var awaitable = _purchasesFetch.Awaitable;
            _store.FetchPurchases();
            return AwaitableUtil.WithTimeout(awaitable, _settings.TimeoutSeconds, () =>
            {
                _purchasesFetch = null;
                return Result<IReadOnlyList<StorePurchase>>.Fail(ErrorKind.Network, "Unity IAP purchase fetch timed out.", ProviderId, "TIMEOUT");
            });
        }

        public override Awaitable<Result> ConfirmAsync(string transactionId)
        {
            if (_store == null || !_pending.TryGetValue(transactionId, out var order))
            {
                // 이번 실행에서 받은 거래가 아니다. 다음 복구 때 FetchPurchases로 다시 받아 확정한다.
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotReady,
                    $"No pending store order for transaction '{transactionId}'.", ProviderId, "NO_PENDING_ORDER"));
            }

            if (_confirming.TryGetValue(transactionId, out var running)) return running.Awaitable;

            var source = new AwaitableCompletionSource<Result>();
            _confirming[transactionId] = source;
            var awaitable = source.Awaitable;
            try
            {
                _store.ConfirmPurchase(order);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                FinishConfirm(transactionId, Result.Fail(ErrorKind.Sdk, e.Message, ProviderId));
            }

            return AwaitableUtil.WithTimeout(awaitable, _settings.TimeoutSeconds, () =>
            {
                _confirming.Remove(transactionId);
                return Result.Fail(ErrorKind.Network, "Unity IAP confirm timed out.", ProviderId, "TIMEOUT");
            });
        }

        private async Awaitable<Result> ConnectAsync()
        {
            try
            {
                await _store.Connect();
                return Result.Success;
            }
            catch (Exception e)
            {
                return Result.Fail(ErrorKind.Sdk, "Unity IAP connect failed: " + e.Message, ProviderId, "CONNECT");
            }
        }

        private List<ProductDefinition> BuildDefinitions()
        {
            var list = new List<ProductDefinition>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var product in _settings.Products)
            {
                var id = product?.Id?.Trim();
                if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;

                var type = product.Type == ProductType.NonConsumable ? IapProductType.NonConsumable : IapProductType.Consumable;
                list.Add(new ProductDefinition(id, UnityIapSettings.ResolveStoreId(product), type));
            }

            return list;
        }

        private void OnProductsFetched(List<IapProduct> fetched)
        {
            var list = new List<ProductInfo>();
            foreach (var setting in _settings.Products)
            {
                var id = setting?.Id?.Trim();
                if (string.IsNullOrEmpty(id)) continue;

                var product = _store.GetProductById(id);
                if (product == null || !product.availableToPurchase) continue;

                var meta = product.metadata;
                var title = string.IsNullOrEmpty(meta?.localizedTitle) ? id : meta.localizedTitle;
                list.Add(new ProductInfo(id, title, meta?.localizedPriceString ?? string.Empty, setting.Type));
            }

            _products = list;
            var source = _productsFetch;
            _productsFetch = null;
            source?.TrySetResult(list.Count > 0
                ? Result.Success
                : Result.Fail(ErrorKind.Sdk, "Unity IAP returned no purchasable products.", ProviderId, "NO_PRODUCTS"));
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            // 일부만 실패하면 OnProductsFetched도 온다. 전부 실패했을 때만 초기화를 실패로 끝낸다.
            if (_store.GetProducts().Count > 0) return;

            var source = _productsFetch;
            _productsFetch = null;
            source?.TrySetResult(Result.Fail(ErrorKind.Sdk, "Unity IAP product fetch failed: " + failure?.FailureReason, ProviderId,
                "FETCH_PRODUCTS"));
        }

        private void OnPurchasePending(PendingOrder order)
        {
            var transactionId = order?.Info?.TransactionID;
            if (string.IsNullOrEmpty(transactionId)) return;

            _pending[transactionId] = order;
            var productId = ProductIdOf(order);

            // 지금 요청한 상품이면 결과로 돌려준다. 아니면(보호자 승인 뒤 도착 등) 다음 복구가 FetchPurchases로 처리한다.
            if (_purchase != null && productId == _purchaseProductId)
            {
                FinishPurchase(Result<StorePurchase>.Ok(new StorePurchase(transactionId, productId, order.Info.Receipt)));
            }
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            if (_purchase == null) return;

            var reason = order?.FailureReason ?? PurchaseFailureReason.Unknown;
            var message = $"{reason}: {order?.Details}";
            switch (reason)
            {
                case PurchaseFailureReason.UserCancelled:
                    FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Cancelled, message, ProviderId, reason.ToString()));
                    break;
                case PurchaseFailureReason.ExistingPurchasePending:
                    FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Pending, message, ProviderId, reason.ToString()));
                    break;
                case PurchaseFailureReason.StoreNotConnected:
                case PurchaseFailureReason.PurchasingUnavailable:
                    FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Network, message, ProviderId, reason.ToString()));
                    break;
                default:
                    FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Sdk, message, ProviderId, reason.ToString()));
                    break;
            }
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            // 보호자 승인 대기. 결제는 아직 안 됐다. 승인되면 OnPurchasePending이 오고 다음 복구가 지급한다.
            if (_purchase == null) return;
            FinishPurchase(Result<StorePurchase>.Fail(ErrorKind.Pending, "The store deferred the purchase (awaiting approval).",
                ProviderId, "DEFERRED"));
        }

        private void OnPurchaseConfirmed(Order order)
        {
            var transactionId = order?.Info?.TransactionID;
            if (string.IsNullOrEmpty(transactionId)) return;

            if (order is FailedOrder failed)
            {
                FinishConfirm(transactionId, Result.Fail(ErrorKind.Sdk, $"{failed.FailureReason}: {failed.Details}", ProviderId,
                    failed.FailureReason.ToString()));
                return;
            }

            _pending.Remove(transactionId);
            FinishConfirm(transactionId, Result.Success);
        }

        private void OnPurchasesFetched(Orders orders)
        {
            var list = new List<StorePurchase>();
            if (orders?.PendingOrders != null)
            {
                foreach (var order in orders.PendingOrders)
                {
                    var transactionId = order?.Info?.TransactionID;
                    if (string.IsNullOrEmpty(transactionId)) continue;

                    _pending[transactionId] = order;
                    list.Add(new StorePurchase(transactionId, ProductIdOf(order), order.Info.Receipt));
                }
            }

            var source = _purchasesFetch;
            _purchasesFetch = null;
            source?.TrySetResult(Result<IReadOnlyList<StorePurchase>>.Ok(list));
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            var source = _purchasesFetch;
            _purchasesFetch = null;
            source?.TrySetResult(Result<IReadOnlyList<StorePurchase>>.Fail(ErrorKind.Network,
                "Unity IAP purchase fetch failed: " + failure?.Message, ProviderId, failure?.FailureReason.ToString()));
        }

        private void FinishPurchase(Result<StorePurchase> result)
        {
            var source = _purchase;
            _purchase = null;
            _purchaseProductId = null;
            source?.TrySetResult(result);
        }

        private void FinishConfirm(string transactionId, Result result)
        {
            if (!_confirming.TryGetValue(transactionId, out var source)) return;
            _confirming.Remove(transactionId);
            source.TrySetResult(result);
        }

        /// <summary>장바구니의 첫 상품 ID(공통 상품 ID). 한 번에 한 상품만 산다.</summary>
        private static string ProductIdOf(Order order)
        {
            var items = order?.CartOrdered?.Items();
            if (items != null && items.Count > 0 && items[0]?.Product?.definition != null) return items[0].Product.definition.id;

            var info = order?.Info?.PurchasedProductInfo;
            return info != null && info.Count > 0 ? info[0].productId : string.Empty;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(PurchaseCategory.Id, Id, context => new UnityIapPurchaseProvider(context));
        }
    }
}
