// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_PURCHASE
using System;
using System.Collections.Generic;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Purchase.Fake;
using Frenil.PlatformServices.Purchase.WebSim;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 결제 카테고리 테스트 창. 상품을 구매하고 미지급 복구, 앱 재시작 흉내로 SPEC 6.4 흐름을 확인한다.
    /// 가운데 시나리오 목록에서 결제 엣지케이스를 골라 적용한다 (모의 실패, 실결제 없음).
    /// 구매는 결과가 오지 않을 수 있어(결제 직후 앱 종료) 창 전체를 막지 않고, 구매 버튼만 IsPurchasing으로 막는다.
    /// </summary>
    public sealed class PurchaseTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private RectTransform _productList;
        [SerializeField] private Button _productTemplate;
        [SerializeField] private Button _buyTwiceButton;
        [SerializeField] private Button _recoverButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private readonly List<Button> _productButtons = new List<Button>();
        private IPurchaseService _subscribed;
        private bool _busy;
        private float _nextRefresh;

        private void Awake()
        {
            _buyTwiceButton.onClick.AddListener(() => _ = BuyTwiceAsync("gem_100"));
            _recoverButton.onClick.AddListener(() => _ = RunAsync(RecoverAsync));
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));
            _closeButton.onClick.AddListener(Close);
            _productTemplate.gameObject.SetActive(false);
            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = "아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n지금은 프로필 설정 그대로입니다. 실결제는 없습니다.";
            Refresh();
        }

        private void OnDestroy()
        {
            if (_subscribed != null) _subscribed.Granted -= OnRecoveredGrant;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        // ------------------------------------------------------------ 상태

        private void Refresh()
        {
            var service = PlatformPurchase.Service;
            EnsureSubscribed(service);
            RebuildProductsIfNeeded(service);

            var server = SampleBackend.Purchases;
            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    스토어: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders));
            _builder.Append("\n결제 진행 중: ").Append(service.IsPurchasing ? "<color=#ffb74d>예</color>" : "아니오")
                .Append("    사용자: ").Append(PlatformServices.Player.PlayerId ?? "<color=#ffb74d>없음</color>");

            var granted = 0;
            foreach (var p in service.Pending)
            {
                if (p.Granted) granted++;
            }

            _builder.Append("\n대기 구매 ").Append(service.Pending.Count).Append("건 (지급 확인됨·확정 대기 ").Append(granted).Append("건)");

            // 제공사 전용 카운터는 그 제공사일 때만 한 줄로 보인다. 실제 스토어(unity-iap 등)는 여기서 알 수 없다.
            var providerId = service.ActiveProviders.Count == 0 ? null : service.ActiveProviders[0];
            if (providerId == FakePurchaseProvider.Id)
            {
                _builder.Append("\n가짜 스토어: 미확정 ").Append(FakeStore.Unconfirmed.Count).Append("건 · 결제 ").Append(FakeStore.PaidCount).Append("회");
            }
            else if (providerId == WebSimPurchaseProvider.Id)
            {
                var web = WebSimPurchaseProvider.Latest;
                _builder.Append("\n웹 결제: 페이지 ").Append(WebPaymentSim.OpenCount)
                    .Append(" · 열림 ").Append(WebPaymentSim.OpenOrderCount)
                    .Append(" · 미확정 ").Append(WebPaymentSim.PaidUnconfirmedCount)
                    .Append(" · 조회 ").Append(web != null ? web.LastPollCount : 0).Append("회")
                    .Append(web != null && web.LastReturned ? "(복귀)" : string.Empty);
            }

            _builder.Append("\n서버 지급 ").Append(server.GrantCount).Append(" / 지급 요청 ").Append(server.GrantRequestCount)
                .Append(" / 주문 ").Append(server.OrderRequestCount);
            var stock = server.RemainingStock("starter_pack");
            if (stock < 1000) _builder.Append("  · 스타터 팩 ").Append(stock).Append("개 남음");
            _info.text = _builder.ToString();

            foreach (var button in _productButtons) button.interactable = service.IsSupported && !service.IsPurchasing;
            _buyTwiceButton.interactable = service.IsSupported && !service.IsPurchasing;
            _recoverButton.interactable = !_busy && service.IsSupported;
            _restartButton.interactable = !_busy;
        }

        /// <summary>서비스는 시나리오 적용과 재시작 때 새로 만들어진다. 복구 지급 알림을 새 서비스에 다시 건다.</summary>
        private void EnsureSubscribed(IPurchaseService service)
        {
            if (ReferenceEquals(service, _subscribed)) return;
            if (_subscribed != null) _subscribed.Granted -= OnRecoveredGrant;
            _subscribed = service;
            _subscribed.Granted += OnRecoveredGrant;
        }

        private void OnRecoveredGrant(PurchaseResult result)
        {
            SampleLog.Info($"복구로 지급 확인: {result.ProductId}{(result.AlreadyGranted ? " (이미 지급됨)" : string.Empty)} · 구매 확정 {(result.Confirmed ? "됨" : "안 됨")}");
        }

        private void RebuildProductsIfNeeded(IPurchaseService service)
        {
            var products = service.Products;
            if (products.Count == _productButtons.Count) return;

            foreach (var button in _productButtons) Destroy(button.gameObject);
            _productButtons.Clear();

            foreach (var product in products)
            {
                var button = Instantiate(_productTemplate, _productList);
                button.name = "Product_" + product.Id;
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    var kind = product.Type == ProductType.Consumable ? "소모품" : "비소모품";
                    label.text = $"{product.Title}  ·  {product.PriceText}  <size=18><color=#9e9e9e>{product.Id} · {kind}</color></size>";
                }

                var productId = product.Id;
                button.onClick.AddListener(() => _ = BuyAsync(productId));
                _productButtons.Add(button);
            }
        }

        // ------------------------------------------------------------ 구매

        private async Awaitable BuyAsync(string productId)
        {
            try
            {
                _lastResult.text = $"'{productId}' 결제 중...";
                SampleLog.Info($"구매 요청: {productId}");
                var result = await PlatformPurchase.Service.PurchaseAsync(productId);
                await HandleResultAsync(productId, result);
            }
            catch (Exception e)
            {
                SampleLog.Error("구매 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        private async Awaitable BuyTwiceAsync(string productId)
        {
            try
            {
                var service = PlatformPurchase.Service;
                var first = service.PurchaseAsync(productId);
                if (first.GetAwaiter().IsCompleted)
                {
                    SampleLog.Info("첫 구매가 바로 끝나 동시 요청이 아닙니다. '결제 창이 3초 열려 있는 동안 연타' 시나리오를 먼저 적용하세요.");
                    await HandleResultAsync(productId, await first);
                    return;
                }

                var second = await service.PurchaseAsync(productId);
                if (second.IsSuccess) SampleLog.Error("두 번째 구매가 성공해 결제가 겹쳤습니다.");
                else SampleLog.Info("두 번째 구매 요청 거절: " + second.Error);
                await HandleResultAsync(productId, await first);
            }
            catch (Exception e)
            {
                SampleLog.Error("구매 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        private async Awaitable HandleResultAsync(string productId, Result<PurchaseResult> result)
        {
            if (result.IsSuccess)
            {
                var r = result.Value;
                SampleLog.Info($"구매 지급: {r.ProductId}{(r.AlreadyGranted ? " (이미 지급됨)" : string.Empty)} · 구매 확정 {(r.Confirmed ? "됨" : "<color=#ffb74d>안 됨(다음 복구 때)</color>")}");
                _lastResult.text =
                    $"<color=#81c784>지급됨</color> {r.ProductId}\n거래 ID: {r.TransactionId}\n이미 지급됨: {(r.AlreadyGranted ? "예 (응답만 유실됐던 경우)" : "아니오")}\n구매 확정: {(r.Confirmed ? "됨" : "안 됨 (다음 복구 때 확정만)")}";
                return;
            }

            var error = result.Error;
            switch (error.Kind)
            {
                case ErrorKind.Cancelled:
                    SampleLog.Info($"구매 취소: {productId} (안내 없음)");
                    _lastResult.text = "결제 창을 닫았습니다. 안내하지 않습니다.";
                    return;
                case ErrorKind.Pending:
                    SampleLog.Error($"구매 확인 중: {productId}{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")} · {error.Message}");
                    _lastResult.text = "<color=#ffb74d>결제 확인 중</color>. 확인되면 지급됩니다.";
                    await AskRetryAsync(productId);
                    return;
                default:
                    SampleLog.Error($"구매 실패: {productId} · {error}");
                    _lastResult.text = $"<color=#ff8a80>{error.Kind}</color>{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}\n{error.Message}";
                    return;
            }
        }

        /// <summary>자동 재시도를 다 쓴 경우: 유저가 지금 다시 시도하거나 나중으로 미룬다 (SPEC 6.4).</summary>
        private async Awaitable AskRetryAsync(string productId)
        {
            var manager = UIManager.Instance;
            if (manager == null) return;

            var popup = await manager.OpenAsync<PurchasePendingPopup>();
            if (popup == null) return;
            popup.Show(productId, PlatformPurchase.Service.Pending.Count);

            var choice = await popup.WaitForCloseAsync();
            if (!choice.IsConfirmed)
            {
                SampleLog.Info("확인 중 팝업: 나중에 (다음 실행 또는 복구 때 확인)");
                return;
            }

            SampleLog.Info("확인 중 팝업: 다시 시도");
            await RunAsync(RecoverAsync);
        }

        // ------------------------------------------------------------ 복구, 재시작, 시나리오

        private async Awaitable RunAsync(Func<Awaitable> action)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await action();
            }
            catch (Exception e)
            {
                SampleLog.Error("예외: " + e.Message);
                Debug.LogException(e);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Awaitable RecoverAsync()
        {
            var service = PlatformPurchase.Service;
            EnsureSubscribed(service);
            var before = service.Pending.Count;
            _lastResult.text = "복구 중...";
            var granted = await service.RecoverAsync();
            SampleLog.Info($"복구: 대기 {before}건 + 스토어 미확정 → {granted}건 완료, 남은 대기 {service.Pending.Count}건");
            _lastResult.text = $"복구: {granted}건 완료, 남은 대기 {service.Pending.Count}건";
        }

        private async Awaitable RestartAsync()
        {
            _lastResult.text = "앱 재시작 흉내 중...";
            var granted = await PurchaseEdgeCaseScenarios.SimulateRestartAsync(EnsureSubscribed);
            SampleLog.Info($"앱 재시작 흉내 완료: 복구로 {granted}건 완료");
            _lastResult.text = $"앱 재시작 흉내: 복구로 {granted}건 완료. 시나리오 실패 설정은 꺼졌습니다.";
        }

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < PurchaseEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = PurchaseEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        private async Awaitable ApplyScenarioAsync(PurchaseEdgeCaseScenario scenario)
        {
            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            var note = await PurchaseEdgeCaseScenarios.ApplyAsync(scenario);
            EnsureSubscribed(PlatformPurchase.Service);
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            _lastResult.text = "시나리오를 적용했습니다. 순서대로 눌러 보세요.";
            SampleLog.Info($"결제 시나리오 적용: [{scenario.Code}] {scenario.Title}");
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class PurchaseTestWindow : UIWindow
    {
    }
}
#endif
