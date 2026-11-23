using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using LobbyFlow.Platform;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 로비 상단 바. 계정(누르면 계정 창), 보석, 광고 보상(하루 한도), 상점, 업적, 설정.
    /// 광고는 우선순위 대체(제공사가 준비 안 되면 다음 제공사)로 보여 주고, 보상은 서버 지급 확인 뒤에만 생긴다.
    /// 광고 제거를 샀으면 광고 없이 바로 보상을 요청한다.
    /// </summary>
    public sealed class LobbyPlatformBar : MonoBehaviour
    {
        [SerializeField] private Button _accountButton;
        [SerializeField] private TMP_Text _account;
        [SerializeField] private TMP_Text _gems;
        [SerializeField] private Button _adButton;
        [SerializeField] private TMP_Text _adLabel;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _achievementsButton;
        [SerializeField] private TMP_Text _achievementsLabel;
        [SerializeField] private Button _settingsButton;

        private bool _watching;
        private bool _opening;

        private void Awake()
        {
            _accountButton.onClick.AddListener(() => Open<AccountPopup>());
            _adButton.onClick.AddListener(() => _ = WatchAdAsync());
            _shopButton.onClick.AddListener(() => Open<ShopPopup>());
            _achievementsButton.onClick.AddListener(() => Open<AchievementsPopup>());
            _settingsButton.onClick.AddListener(() => Open<SettingsPopup>());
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
                : $"{GamePlatform.AccountName(user)} <size=80%><color=#aab>{user.PlayerId}</color></size>{(user.IsOffline ? " <color=#ffb74d>(오프라인)</color>" : string.Empty)}";

            var signedIn = PlatformServices.Player.PlayerId != null;
            var ads = PlatformAds.Service;
            var adFree = GamePlatform.OwnsRemoveAds;
            var left = GamePlatform.AdsLeftToday;
            _adButton.gameObject.SetActive(ads.IsSupported || adFree);
            _adLabel.text = adFree ? $"보석 받기 {left}/{DemoServer.DailyAdLimit}" : $"광고 보고 보석 {left}/{DemoServer.DailyAdLimit}";
            _adButton.interactable = signedIn && !_watching && left > 0 && (adFree || ads.State == ServiceState.Ready);

            _shopButton.gameObject.SetActive(PlatformPurchase.Service.IsSupported);
            _shopButton.interactable = signedIn;

            var achievements = GameProgress.AllAchievements;
            _achievementsButton.gameObject.SetActive(PlatformAchievements.Service.IsSupported);
            var unlocked = 0;
            foreach (var achievement in achievements)
            {
                if (achievement.Unlocked) unlocked++;
            }

            _achievementsLabel.text = $"업적 {unlocked}/{achievements.Count}";
        }

        private async void Open<T>() where T : UIBase
        {
            var manager = UIManager.Instance;
            if (manager == null || _opening || manager.IsOpen<T>()) return;
            _opening = true;
            try
            {
                await manager.OpenAsync<T>(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _opening = false;
            }
        }

        private async Awaitable WatchAdAsync()
        {
            if (_watching) return;
            _watching = true;
            try
            {
                Result<AdRewardGrant> claim;
                string provider;
                if (GamePlatform.OwnsRemoveAds)
                {
                    provider = "광고 제거";
                    claim = await GamePlatform.ClaimAdFreeRewardAsync();
                }
                else
                {
                    var shown = await ShowAdAsync();
                    if (shown == null) return;
                    provider = shown.ProviderId;
                    claim = await PlatformAds.ClaimRewardAsync(shown);
                }

                if (claim.IsSuccess)
                {
                    GameProgress.Increment(GameProgress.WatchAds);
                    MessageToast.Show($"보석 {claim.Value.Amount}개를 받았습니다. ({provider})");
                }
                else if (claim.Error.Kind == ErrorKind.Pending)
                {
                    MessageToast.Show("보상 확인 중입니다. 확인되면 지급됩니다(다음 접속 때 자동).");
                }
                else if (claim.Error.SdkCode == "DAILY_LIMIT")
                {
                    MessageToast.Show($"오늘 받을 수 있는 광고 보상({DemoServer.DailyAdLimit}번)을 모두 받았습니다.");
                }
                else
                {
                    LobbyLog.Warning($"광고 보상 실패: {claim.Error}");
                    MessageToast.Show(AccountPopup.Describe(claim.Error, "보상을 받지 못했습니다."));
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

        /// <summary>광고를 끝까지 봤으면 시청 결과, 아니면 null(안내는 여기서 한다).</summary>
        private static async Awaitable<AdShowResult> ShowAdAsync()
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
                    return null;
                }
            }

            var shown = await ads.ShowRewardedAsync(GamePlatform.RewardPlacement);
            if (!shown.IsSuccess)
            {
                LobbyLog.Warning($"광고 표시 실패: {shown.Error}");
                MessageToast.Show("광고를 표시하지 못했습니다.");
                return null;
            }

            if (shown.Value.Outcome != AdShowOutcome.Completed)
            {
                LobbyLog.Info($"광고 중간에 닫음 ({shown.Value.ProviderId})");
                MessageToast.Show("광고를 끝까지 보지 않아 보상이 없습니다.");
                return null;
            }

            return shown.Value;
        }
    }
}
