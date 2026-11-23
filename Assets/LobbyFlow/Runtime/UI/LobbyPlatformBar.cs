using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using LobbyFlow.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 로비 상단의 계정과 보석 표시, 광고 보상과 보석 구매 버튼.
    /// 광고는 우선순위 대체(제공사가 준비 안 되면 다음 제공사), 보상은 서버 지급 확인 뒤에만 더한다.
    /// 구매는 서버 지급 확인 뒤 보석을 더하고, 확인 중(Pending)이면 다음 실행이나 복구 때 더한다.
    /// </summary>
    public sealed class LobbyPlatformBar : MonoBehaviour
    {
        private const string GemProduct = "gem_100";

        [SerializeField] private TMP_Text _account;
        [SerializeField] private TMP_Text _gems;
        [SerializeField] private Button _adButton;
        [SerializeField] private Button _buyButton;

        private bool _watching;
        private bool _buying;

        private void Awake()
        {
            _adButton.onClick.AddListener(() => _ = WatchAdAsync());
            _buyButton.onClick.AddListener(() => _ = BuyGemsAsync());
            GamePlatform.Wallet.Changed += OnGemsChanged;
            GameProgress.AchievementUnlocked += OnAchievementUnlocked;
        }

        private async void Start()
        {
            // 에디터에서 로비를 바로 실행하면 Boot를 거치지 않으므로 여기서 초기화한다.
            await GamePlatform.InitializeAsync();
            if (this == null) return;

            OnGemsChanged(GamePlatform.Wallet.Balance);
            Refresh();
        }

        private void OnDestroy()
        {
            GamePlatform.Wallet.Changed -= OnGemsChanged;
            GameProgress.AchievementUnlocked -= OnAchievementUnlocked;
        }

        private void Update()
        {
            if (Time.frameCount % 15 == 0) Refresh();
        }

        private static void OnAchievementUnlocked(string name) => MessageToast.Show($"업적 달성: {name}");

        private void OnGemsChanged(int balance)
        {
            if (_gems != null) _gems.text = $"보석 {balance:N0}";
        }

        private void Refresh()
        {
            if (!GamePlatform.IsInitialized) return;

            var user = PlatformAuth.Service.CurrentUser;
            _account.text = user == null
                ? "로그인 안 됨"
                : $"{(user.IsAnonymous ? "게스트" : user.DisplayName)} · {user.PlayerId}{(user.IsOffline ? " <color=#ffb74d>(오프라인)</color>" : string.Empty)}";

            var signedIn = PlatformServices.Player.PlayerId != null;
            var ads = PlatformAds.Service;
            var purchase = PlatformPurchase.Service;
            _adButton.gameObject.SetActive(ads.IsSupported);
            _buyButton.gameObject.SetActive(purchase.IsSupported);
            _adButton.interactable = signedIn && !_watching && ads.State == ServiceState.Ready;
            _buyButton.interactable = signedIn && !_buying && !purchase.IsPurchasing && purchase.State == ServiceState.Ready;
        }

        private async Awaitable WatchAdAsync()
        {
            if (_watching) return;
            _watching = true;
            try
            {
                var ads = PlatformAds.Service;
                if (!ads.IsReady(GamePlatform.RewardPlacement))
                {
                    MessageToast.Show("광고를 불러오는 중입니다.");
                    var load = await ads.LoadAsync(GamePlatform.RewardPlacement);
                    if (!load.IsSuccess)
                    {
                        LobbyLog.Warning($"광고 불러오기 실패: {load.Error}");
                        MessageToast.Show("지금은 볼 수 있는 광고가 없습니다. 잠시 뒤 다시 시도해 주세요.");
                        return;
                    }
                }

                var shown = await ads.ShowRewardedAsync(GamePlatform.RewardPlacement);
                if (!shown.IsSuccess)
                {
                    LobbyLog.Warning($"광고 표시 실패: {shown.Error}");
                    MessageToast.Show("광고를 표시하지 못했습니다.");
                    return;
                }

                if (shown.Value.Outcome != AdShowOutcome.Completed)
                {
                    LobbyLog.Info($"광고 중간에 닫음 ({shown.Value.ProviderId})");
                    return;
                }

                var playerId = PlatformServices.Player.PlayerId;
                var claim = await PlatformAds.ClaimRewardAsync(shown.Value);
                if (claim.IsSuccess)
                {
                    GamePlatform.Wallet.Add(playerId, "ad:" + claim.Value.WatchId, claim.Value.Amount, $"광고 보상 {shown.Value.ProviderId}");
                    GameProgress.Increment(GameProgress.WatchAds);
                    MessageToast.Show($"보석 {claim.Value.Amount}개를 받았습니다.");
                }
                else if (claim.Error.Kind == ErrorKind.Pending)
                {
                    MessageToast.Show("보상 확인 중입니다. 확인되면 지급됩니다.");
                }
                else
                {
                    LobbyLog.Warning($"광고 보상 실패: {claim.Error}");
                    MessageToast.Show("보상을 받지 못했습니다.");
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _watching = false;
            }
        }

        private async Awaitable BuyGemsAsync()
        {
            if (_buying) return;
            _buying = true;
            try
            {
                var playerId = PlatformServices.Player.PlayerId;
                var result = await PlatformPurchase.Service.PurchaseAsync(GemProduct);
                if (result.IsSuccess)
                {
                    var gems = GamePlatform.GemsFor(result.Value.ProductId);
                    GamePlatform.Wallet.Add(playerId, "iap:" + result.Value.TransactionId, gems, $"구매 {result.Value.ProductId}");
                    GameProgress.Unlock(GameProgress.FirstPurchase);
                    MessageToast.Show($"보석 {gems}개를 구매했습니다.");
                    return;
                }

                switch (result.Error.Kind)
                {
                    case ErrorKind.Cancelled:
                        return;
                    case ErrorKind.Pending:
                        MessageToast.Show("결제 확인 중입니다. 확인되면 지급됩니다.");
                        return;
                    default:
                        LobbyLog.Warning($"구매 실패: {result.Error}");
                        MessageToast.Show("구매하지 못했습니다.");
                        return;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _buying = false;
            }
        }
    }
}
