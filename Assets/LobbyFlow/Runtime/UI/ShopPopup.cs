using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Purchase;
using LobbyFlow.Platform;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 상점. 보석 100개(소모품), 스타터 팩(계정당 1회), 광고 제거(비소모품)와 구매 복원.
    /// 서버가 지급을 확인한 뒤에만 보석과 상품이 생긴다. 확인이 늦으면 "확인 중"을 안내하고, 다음 로그인 때 자동으로 지급된다.
    /// </summary>
    public sealed class ShopPopup : UIPopup
    {
        [SerializeField] private ShopRowView _gemRow;
        [SerializeField] private ShopRowView _starterRow;
        [SerializeField] private ShopRowView _removeAdsRow;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _restoreButton;
        [SerializeField] private Button _closeButton;

        private bool _busy;
        private float _nextRefresh;

        private void Awake()
        {
            _gemRow.BuyButton.onClick.AddListener(() => Run(() => BuyAsync(DemoServer.GemPack)));
            _starterRow.BuyButton.onClick.AddListener(() => Run(() => BuyAsync(DemoServer.StarterPack)));
            _removeAdsRow.BuyButton.onClick.AddListener(() => Run(() => BuyAsync(DemoServer.RemoveAds)));
            _restoreButton.onClick.AddListener(() => Run(RestoreAsync));
            _closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpened()
        {
            _status.text = StoreNote(PlatformPurchase.Service);
            Refresh();
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var service = PlatformPurchase.Service;
            var server = GamePlatform.Server;
            var playerId = PlatformServices.Player.PlayerId;
            var ready = service.IsSupported && service.State == ServiceState.Ready && playerId != null && !_busy && !service.IsPurchasing;

            _gemRow.Set($"<b>보석 100개</b>  <size=80%><color=#aab>{Price(service, DemoServer.GemPack)} · 소모품</color></size>", "구매", ready);

            var starterBought = server != null && server.BoughtStarter(playerId);
            _starterRow.Set($"<b>스타터 팩</b>  <size=80%><color=#aab>{Price(service, DemoServer.StarterPack)} · 보석 500개 · 계정당 1회</color></size>",
                starterBought ? "구매함" : "구매", ready && !starterBought);

            var owned = server != null && server.OwnsRemoveAds(playerId);
            _removeAdsRow.Set($"<b>광고 제거</b>  <size=80%><color=#aab>{Price(service, DemoServer.RemoveAds)} · 광고 없이 바로 보상 · 영구</color></size>",
                owned ? "보유 중" : "구매", ready && !owned);

            _restoreButton.interactable = ready;
        }

        /// <summary>창을 열 때의 안내. 스토어에 연결하지 못했으면 버튼이 꺼진 이유를 알린다.</summary>
        private static string StoreNote(IPurchaseService service)
        {
            if (!service.IsSupported) return "이 플랫폼에서는 상점을 쓸 수 없습니다.";
            if (service.State != ServiceState.Ready)
            {
                return "<color=#ffb74d>스토어에 연결하지 못했습니다.</color> 네트워크와 스토어 로그인을 확인한 뒤 게임을 다시 시작해 주세요.";
            }

            var store = service.ActiveProviders.Count > 0 ? service.ActiveProviders[0] : string.Empty;
            return store == "fake" ? "실제 결제는 일어나지 않습니다(가짜 스토어)." : $"스토어: {store}. 데모라 서버 지급은 데모 서버가 흉내 냅니다.";
        }

        private static string Price(IPurchaseService service, string productId)
        {
            foreach (var product in service.Products)
            {
                if (product.Id == productId) return product.PriceText;
            }

            return "-";
        }

        private async void Run(Func<Awaitable> action)
        {
            if (_busy) return;
            _busy = true;
            Refresh();
            try
            {
                await action();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _busy = false;
                if (this != null && IsOpen) Refresh();
            }
        }

        private async Awaitable BuyAsync(string productId)
        {
            var name = GamePlatform.ProductName(productId);
            _status.text = $"{name} 결제 중…";
            var result = await PlatformPurchase.Service.PurchaseAsync(productId);
            if (result.IsSuccess)
            {
                GameProgress.Unlock(GameProgress.FirstPurchase);
                var gems = DemoServer.GemsFor(productId);
                _status.text = gems > 0 ? $"{name} 구매 완료: 보석 {gems}개" : $"{name} 구매 완료";
                MessageToast.Show(_status.text);
                return;
            }

            var error = result.Error;
            switch (error.Kind)
            {
                case ErrorKind.Cancelled:
                    _status.text = "결제를 취소했습니다.";
                    return;
                case ErrorKind.Pending:
                    _status.text = "<color=#ffb74d>결제 확인 중입니다.</color> 확인되면 지급됩니다(다음 접속 때 자동).";
                    MessageToast.Show("결제 확인 중입니다. 확인되면 지급됩니다.");
                    return;
            }

            _status.text = error.SdkCode switch
            {
                "SOLD_OUT" => "스타터 팩은 계정당 한 번만 살 수 있습니다.",
                "ALREADY_OWNED" => "이미 가지고 있는 상품입니다.",
                _ => AccountPopup.Describe(error, "구매하지 못했습니다."),
            };
            LobbyLog.Warning($"구매 실패: {error}");
        }

        /// <summary>끝나지 않은 결제를 다시 확인하고, 서버의 보유 상품을 다시 읽는다.</summary>
        private async Awaitable RestoreAsync()
        {
            _status.text = "구매 복원 중…";
            var recovered = await PlatformPurchase.Service.RecoverAsync();
            var owned = GamePlatform.OwnsRemoveAds ? " · 광고 제거 보유 중" : string.Empty;
            _status.text = recovered > 0 ? $"끝나지 않았던 구매 {recovered}건을 지급했습니다{owned}" : $"복원할 구매가 없습니다{owned}";
        }
    }
}
