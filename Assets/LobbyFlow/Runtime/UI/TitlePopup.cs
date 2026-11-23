using System.Threading;
using LobbyFlow.Platform;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 로그인 화면. 게스트로 시작하거나 데모 계정 A, B로 로그인한다(가짜 SDK의 로그인 창 흉내).
    /// 지난번에 로그인해 둔 계정이 있으면 Boot가 자동 로그인하고 이 화면을 건너뛴다. 닫을 수 없다.
    /// </summary>
    public sealed class TitlePopup : UIPopup
    {
        /// <summary>게스트를 골랐을 때 돌려주는 값.</summary>
        public const string Guest = "";

        [SerializeField] private TMP_Text _notice;
        [SerializeField] private Button _guestButton;
        [SerializeField] private Button _accountAButton;
        [SerializeField] private Button _accountBButton;

        private string _choice;

        protected override UIViewOptions DefaultOptions => new() { BlockClose = true };

        private void Awake()
        {
            _guestButton.onClick.AddListener(() => Choose(Guest));
            _accountAButton.onClick.AddListener(() => Choose(GamePlatform.DemoAccounts[0].Id));
            _accountBButton.onClick.AddListener(() => Choose(GamePlatform.DemoAccounts[1].Id));
            _accountAButton.GetComponentInChildren<TMP_Text>(true).text = $"{GamePlatform.DemoAccounts[0].Name}로 로그인";
            _accountBButton.GetComponentInChildren<TMP_Text>(true).text = $"{GamePlatform.DemoAccounts[1].Name}로 로그인";
        }

        private void Choose(string choice)
        {
            _choice = choice;
            CloseConfirmed();
        }

        /// <summary>로그인 방법을 고르게 한다. 게스트면 Guest, 아니면 데모 계정 ID. 팝업을 열지 못하면 null.</summary>
        public static async Awaitable<string> ChooseAsync(string notice, CancellationToken cancellationToken)
        {
            var manager = UIManager.Instance;
            if (manager == null)
                return null;

            var popup = await manager.OpenAsync<TitlePopup>(cancellationToken);
            if (popup == null)
                return null;

            popup._choice = null;
            popup._notice.text = string.IsNullOrEmpty(notice)
                ? "게스트로 시작하면 이 기기에만 진행이 남습니다. 나중에 계정에 연결할 수 있습니다."
                : notice;
            await popup.WaitForCloseAsync();
            return popup._choice;
        }
    }
}
