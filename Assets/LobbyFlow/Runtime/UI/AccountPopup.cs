using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Auth;
using LobbyFlow.Platform;
using LobbyFlow.Scenes;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 계정 창. 지금 계정을 보여 주고, 게스트면 데모 계정에 연결(진행 유지), 다른 계정으로 전환, 로그아웃(로그인 화면으로)을 한다.
    /// </summary>
    public sealed class AccountPopup : UIPopup
    {
        [SerializeField] private TMP_Text _current;
        [SerializeField] private TMP_Text _detail;
        [SerializeField] private GameObject _linkGroup;
        [SerializeField] private Button _linkAButton;
        [SerializeField] private Button _linkBButton;
        [SerializeField] private Button _switchAButton;
        [SerializeField] private Button _switchBButton;
        [SerializeField] private Button _switchGuestButton;
        [SerializeField] private Button _signOutButton;
        [SerializeField] private Button _closeButton;

        private bool _busy;

        private void Awake()
        {
            var a = GamePlatform.DemoAccounts[0];
            var b = GamePlatform.DemoAccounts[1];
            Label(_linkAButton, $"{a.Name}에 연결");
            Label(_linkBButton, $"{b.Name}에 연결");
            Label(_switchAButton, $"{a.Name}로 전환");
            Label(_switchBButton, $"{b.Name}로 전환");

            _linkAButton.onClick.AddListener(() => Run(() => LinkAsync(a.Id)));
            _linkBButton.onClick.AddListener(() => Run(() => LinkAsync(b.Id)));
            _switchAButton.onClick.AddListener(() => Run(() => SwitchAsync(a.Id)));
            _switchBButton.onClick.AddListener(() => Run(() => SwitchAsync(b.Id)));
            _switchGuestButton.onClick.AddListener(() => Run(() => SwitchAsync(null)));
            _signOutButton.onClick.AddListener(() => Run(SignOutAsync));
            _closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpened() => Refresh();

        private static void Label(Button button, string text) => button.GetComponentInChildren<TMP_Text>(true).text = text;

        private void Refresh()
        {
            var user = PlatformAuth.Service.CurrentUser;
            _current.text = GamePlatform.AccountName(user);
            _detail.text = user == null
                ? "로그인하지 않았습니다."
                : $"게임 사용자 ID {user.PlayerId}\n{(user.IsAnonymous ? "게스트 진행은 이 기기에만 묶여 있습니다. 계정에 연결하면 다른 기기에서도 이어 할 수 있습니다." : "이 계정으로 로그인하면 어느 기기에서나 같은 진행입니다.")}" +
                  (user.IsOffline ? "\n<color=#ffb74d>오프라인: 서버에 다시 연결되면 확인합니다.</color>" : string.Empty);

            var guest = user != null && user.IsAnonymous;
            _linkGroup.SetActive(guest);
            _switchAButton.gameObject.SetActive(user == null || user.ProviderUserId != GamePlatform.DemoAccounts[0].Id);
            _switchBButton.gameObject.SetActive(user == null || user.ProviderUserId != GamePlatform.DemoAccounts[1].Id);

            foreach (var button in new[] { _linkAButton, _linkBButton, _switchAButton, _switchBButton, _switchGuestButton, _signOutButton })
                button.interactable = !_busy;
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

        private async Awaitable LinkAsync(string accountId)
        {
            var result = await GamePlatform.LinkAsync(accountId);
            if (result.IsSuccess)
            {
                MessageToast.Show($"{GamePlatform.AccountName(result.Value)}에 연결했습니다. 진행은 그대로입니다.");
                return;
            }

            MessageToast.Show(result.Error.SdkCode == "ACCOUNT_IN_USE"
                ? "이미 다른 진행이 있는 계정입니다. 그 진행으로 가려면 '전환'을 고르세요."
                : Describe(result.Error, "계정에 연결하지 못했습니다."));
        }

        private async Awaitable SwitchAsync(string accountId)
        {
            var result = await GamePlatform.SignInAsync(accountId);
            if (result.IsSuccess)
            {
                MessageToast.Show($"{GamePlatform.AccountName(result.Value)}{(result.Value.IsNewPlayer ? " (새로 시작)" : string.Empty)}(으)로 전환했습니다.");
                return;
            }

            MessageToast.Show(Describe(result.Error, "로그인하지 못했습니다."));
            // 전환하다 로그인을 못 했으면 로그인 화면으로 간다.
            if (PlatformAuth.Service.CurrentUser == null)
            {
                Close();
                SceneFlow.Load(SceneFlow.Boot);
            }
        }

        private async Awaitable SignOutAsync()
        {
            var result = await GamePlatform.SignOutAsync();
            if (!result.IsSuccess)
            {
                MessageToast.Show("로그아웃하지 못했습니다.");
                return;
            }

            Close();
            SceneFlow.Load(SceneFlow.Boot);
        }

        internal static string Describe(ServiceError error, string fallback)
        {
            if (error == null) return fallback;
            switch (error.Kind)
            {
                case ErrorKind.Network: return "서버에 연결할 수 없습니다. 잠시 뒤 다시 시도해 주세요.";
                case ErrorKind.Cancelled: return "취소했습니다.";
                default: return error.SdkCode == "BANNED" ? "이용이 제한된 계정입니다." : fallback;
            }
        }
    }
}
