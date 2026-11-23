using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>결제 서비스가 쓰는 바깥 값. 기본값은 PlatformPurchase 설정을 읽고, 테스트는 갈아 끼운다.</summary>
    internal sealed class PurchaseDependencies
    {
        public Func<IPurchaseBackend> Backend = () => PlatformPurchase.Backend;
        public Func<IPendingPurchaseStore> Store = () => PlatformPurchase.Store;
        public Func<string> PlayerId = () => PlatformServices.Player.PlayerId;
        public Func<DateTime> UtcNow = () => DateTime.UtcNow;
        public Func<float, Awaitable> Delay = AwaitableUtil.RealtimeDelay;
        public GrantRetryPolicy RetryPolicy = GrantRetryPolicy.Default;
        public float RequestTimeoutSeconds = 10f;
        public float InputCooldownSeconds = 1f;

        /// <summary>초기화가 끝나면, 그리고 사용자가 바뀌면 미지급 복구를 스스로 시작한다(SPEC 5.3 초기화 5단계).</summary>
        public bool AutoRecover = true;
        public Func<IPlayerContext> PlayerChanges = () => PlatformServices.Player;
    }

    /// <summary>결제 흐름과 미지급 복구 (SPEC 6.4).</summary>
    internal sealed class PurchaseService : PlatformServiceBase, IPurchaseService, IDisposable
    {
        private readonly PurchaseProviderBase _provider;
        private readonly PurchaseDependencies _deps;
        private readonly HashSet<string> _inFlight = new HashSet<string>(StringComparer.Ordinal);
        private PurchaseGrantQueue _queue;
        private IPendingPurchaseStore _store;
        private bool _recovering;
        private int _lastRecovered;
        private IPlayerContext _player;
        // 0이면 첫 구매는 항상 통과한다(long.MinValue는 뺄셈이 넘쳐 첫 구매를 막는다).
        private long _lastPurchaseTicks;

        public PurchaseService(PurchaseProviderBase provider, PurchaseDependencies deps = null)
            : base(new[] { provider.ProviderId })
        {
            _provider = provider;
            _deps = deps ?? new PurchaseDependencies();
        }

        public event Action<PurchaseResult> Granted;

        public IReadOnlyList<ProductInfo> Products => State == ServiceState.Ready ? _provider.Products : Array.Empty<ProductInfo>();

        public bool IsPurchasing { get; private set; }

        public IReadOnlyList<PendingPurchase> Pending =>
            _queue == null ? (IReadOnlyList<PendingPurchase>)Array.Empty<PendingPurchase>() : _queue.Items;

        private long Now => _deps.UtcNow().Ticks;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _store = _deps.Store() ?? new FilePendingPurchaseStore();
            _queue = PurchaseGrantQueue.Deserialize(LoadSafe(), _deps.RetryPolicy);

            try
            {
                return await _provider.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }
        }

        public async Awaitable<Result<PurchaseResult>> PurchaseAsync(string productId)
        {
            if (State != ServiceState.Ready) return Fail(ErrorKind.NotReady, "Purchase service is not initialized.");

            var backend = _deps.Backend();
            if (backend == null) return Fail(ErrorKind.NotSupported, "No purchase backend. Call PlatformPurchase.Configure first.");

            var playerId = _deps.PlayerId();
            if (string.IsNullOrEmpty(playerId)) return Fail(ErrorKind.NotReady, "No player id. Set PlatformServices.Player (or sign in) first.");

            // 결제 중 재입력, 1초 안의 연타를 막는다. 게임 시간은 막지 않는다.
            if (IsPurchasing) return Fail(ErrorKind.NotReady, "Another purchase is in progress.");
            if (Now - _lastPurchaseTicks < TimeSpan.FromSeconds(_deps.InputCooldownSeconds).Ticks)
            {
                return Fail(ErrorKind.NotReady, "Purchase button pressed too fast.");
            }

            if (FindProduct(productId) == null) return Fail(ErrorKind.NotSupported, $"Unknown product '{productId}'.");

            IsPurchasing = true;
            _lastPurchaseTicks = Now;
            try
            {
                // 1. 서버 주문. 한정 상품은 여기서 수량을 확보한다. 실패하면 스토어 결제를 시작하지 않는다.
                var order = await WithTimeout(backend.CreateOrderAsync(productId, playerId), "Create order");
                if (!order.IsSuccess) return Result<PurchaseResult>.Fail(order.Error);

                // 2. 스토어 결제.
                Result<StorePurchase> paid;
                try
                {
                    paid = await _provider.PurchaseAsync(productId, order.Value.OrderId);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    paid = Result<StorePurchase>.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
                }

                if (!paid.IsSuccess) return Result<PurchaseResult>.Fail(paid.Error);

                // 3. 지급 요청 전에 디스크에 먼저 저장한다. 이후 앱이 꺼져도 복구가 같은 경로로 지급한다.
                var record = new PendingPurchase(paid.Value.TransactionId, paid.Value.ProductId, _provider.ProviderId, playerId,
                    order.Value.OrderId, paid.Value.Receipt, Now);
                if (_queue.Add(record)) Save();

                // 4~5. 지급과 구매 확정.
                return await CompleteAsync(record.TransactionId, backend, false);
            }
            finally
            {
                IsPurchasing = false;
            }
        }

        protected override void OnReady()
        {
            if (!_deps.AutoRecover) return;
            _player = _deps.PlayerChanges?.Invoke();
            if (_player != null) _player.PlayerIdChanged += OnPlayerIdChanged;
            if (!string.IsNullOrEmpty(_deps.PlayerId())) RecoverInBackground();
        }

        public void Dispose()
        {
            if (_player != null) _player.PlayerIdChanged -= OnPlayerIdChanged;
            _player = null;
        }

        private void OnPlayerIdChanged(string playerId)
        {
            if (!string.IsNullOrEmpty(playerId) && State == ServiceState.Ready) RecoverInBackground();
        }

        /// <summary>게임 코드가 부르지 않아도 지난 실행의 구매를 보낸다. 결과는 Granted로 알린다.</summary>
        private async void RecoverInBackground()
        {
            try
            {
                await RecoverAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public async Awaitable<int> RecoverAsync()
        {
            if (State != ServiceState.Ready) return 0;
            if (_recovering)
            {
                // 이미 도는 복구(자동 복구 등)가 끝나기를 기다렸다가 그 결과를 돌려준다.
                while (_recovering) await Awaitable.NextFrameAsync();
                return _lastRecovered;
            }

            var backend = _deps.Backend();
            if (backend == null) return 0;

            _recovering = true;
            var granted = 0;
            try
            {
                // 스토어의 미확정 거래 중 대기열에 없는 것(저장 전에 앱이 꺼진 경우)을 합친다.
                Result<IReadOnlyList<StorePurchase>> unconfirmed;
                try
                {
                    unconfirmed = await _provider.GetUnconfirmedAsync();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    unconfirmed = Result<IReadOnlyList<StorePurchase>>.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
                }

                if (unconfirmed.IsSuccess)
                {
                    foreach (var purchase in unconfirmed.Value)
                    {
                        _queue.Add(new PendingPurchase(purchase.TransactionId, purchase.ProductId, _provider.ProviderId,
                            _deps.PlayerId(), string.Empty, purchase.Receipt, Now));
                    }
                }
                else
                {
                    LogWarning($"Could not read unconfirmed purchases: {unconfirmed.Error}");
                }

                _queue.ResumeAll(Now);
                Save();

                var ids = new List<string>();
                foreach (var item in _queue.Items) ids.Add(item.TransactionId);

                foreach (var id in ids)
                {
                    if (_inFlight.Contains(id)) continue; // 지금 구매 흐름이 처리 중인 거래
                    var result = await CompleteAsync(id, backend, true);
                    if (!result.IsSuccess) continue;
                    granted++;
                    Granted?.Invoke(result.Value);
                }
            }
            finally
            {
                _lastRecovered = granted;
                _recovering = false;
            }

            return granted;
        }

        /// <summary>정상 구매와 복구가 함께 쓰는 경로: 지급(필요하면) → 구매 확정 → 대기열 삭제.</summary>
        private async Awaitable<Result<PurchaseResult>> CompleteAsync(string transactionId, IPurchaseBackend backend, bool recovered)
        {
            _inFlight.Add(transactionId);
            try
            {
                var record = _queue.Find(transactionId);
                if (record == null) return Fail(ErrorKind.Backend, $"Purchase '{transactionId}' is no longer pending.");

                var alreadyGranted = false;
                if (!record.Granted)
                {
                    var grant = await GrantWithRetryAsync(record, backend);
                    if (!grant.IsSuccess) return Result<PurchaseResult>.Fail(grant.Error);
                    alreadyGranted = grant.Value.AlreadyGranted;
                    _queue.MarkGranted(transactionId);
                    Save();

                    // 이번에 서버 지급을 확인한 거래만 내보낸다. 구매 확정만 다시 하는 복구는 내보내지 않는다(분석 중복 방지).
                    PlatformEvents.Emit(PurchaseCategory.Id, PlatformEvents.Names.PurchaseCompleted, new Dictionary<string, object>
                    {
                        { "product_id", record.ProductId },
                        { "provider", record.ProviderId },
                        { "recovered", recovered },
                    });
                }

                Result confirm;
                try
                {
                    confirm = await _provider.ConfirmAsync(transactionId);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    confirm = Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
                }

                if (confirm.IsSuccess)
                {
                    _queue.Remove(transactionId);
                    Save();
                }
                else
                {
                    // 지급은 끝났다. 구매 확정만 다음 복구 때 다시 한다(재지급 없음).
                    LogWarning($"Store confirm failed for '{transactionId}': {confirm.Error}. Will retry on recover.");
                }

                return Result<PurchaseResult>.Ok(new PurchaseResult(record.ProductId, transactionId, record.ProviderId,
                    alreadyGranted, confirm.IsSuccess, recovered));
            }
            finally
            {
                _inFlight.Remove(transactionId);
            }
        }

        private async Awaitable<Result<PurchaseGrant>> GrantWithRetryAsync(PendingPurchase record, IPurchaseBackend backend)
        {
            while (true)
            {
                var request = new PurchaseGrantRequest(record.TransactionId, record.ProductId, record.ProviderId, record.PlayerId,
                    record.OrderId, record.Receipt);

                Result<PurchaseGrant> result;
                try
                {
                    result = await WithTimeout(backend.GrantAsync(request), "Grant");
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    result = Result<PurchaseGrant>.Fail(ErrorKind.Network, e.Message);
                }

                if (result.IsSuccess) return result;

                var failure = result.Error.Kind == ErrorKind.Backend ? GrantFailure.Rejected : GrantFailure.Retriable;
                var state = _queue.MarkFailed(record.TransactionId, failure, Now);
                Save();

                // 거절: 지급하지 않고 구매 확정도 하지 않는다(스토어가 미확정 결제를 환불 처리하게 둔다).
                if (state == GrantState.Removed) return result;

                if (state == GrantState.AwaitingUser)
                {
                    return Result<PurchaseGrant>.Fail(new ServiceError(ErrorKind.Pending,
                        $"Payment may have completed. It will be granted when the server confirms. Last: {result.Error.Message}",
                        result.Error.ProviderId, result.Error.SdkCode));
                }

                var waitSeconds = (float)Math.Max(0, TimeSpan.FromTicks(record.NextAttemptTicks - Now).TotalSeconds);
                await _deps.Delay(waitSeconds);
            }
        }

        private Awaitable<Result<T>> WithTimeout<T>(Awaitable<Result<T>> task, string what)
        {
            var timeout = _deps.RequestTimeoutSeconds;
            return AwaitableUtil.WithTimeout(task, timeout,
                () => Result<T>.Fail(ErrorKind.Network, $"{what} timed out after {timeout:0.#}s."), _deps.Delay);
        }

        private ProductInfo FindProduct(string productId)
        {
            foreach (var product in _provider.Products)
            {
                if (product.Id == productId) return product;
            }

            return null;
        }

        private string LoadSafe()
        {
            try
            {
                return _store.Load();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        private void Save()
        {
            try
            {
                _store.Save(_queue.Serialize());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static Result<PurchaseResult> Fail(ErrorKind kind, string message) => Result<PurchaseResult>.Fail(kind, message);

        private static void LogWarning(string message)
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices.Purchase] {message}");
        }
    }

    internal sealed class UnsupportedPurchaseService : UnsupportedServiceBase, IPurchaseService
    {
        public UnsupportedPurchaseService() : base(PurchaseCategory.Id)
        {
        }

        public event Action<PurchaseResult> Granted
        {
            add { }
            remove { }
        }

        public IReadOnlyList<ProductInfo> Products => Array.Empty<ProductInfo>();

        public bool IsPurchasing => false;

        public IReadOnlyList<PendingPurchase> Pending => Array.Empty<PendingPurchase>();

        public Awaitable<Result<PurchaseResult>> PurchaseAsync(string productId)
        {
            return Completed(Result<PurchaseResult>.Fail(NotSupportedResult().Error));
        }

        public Awaitable<int> RecoverAsync() => Completed(0);
    }
}
