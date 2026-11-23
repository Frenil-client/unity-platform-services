using System.Threading;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>두 가지 중 하나를 고르게 하는 팝업(재시도/종료, 동의/거절 등). 뒤로가기와 Dim 클릭으로 닫히지 않는다.</summary>
    public sealed class ErrorPopup : UIPopup
    {
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _quitButton;

        protected override UIViewOptions DefaultOptions => new() { BlockClose = true };

        private void Awake()
        {
            _retryButton.onClick.AddListener(CloseConfirmed);
            _quitButton.onClick.AddListener(CloseCancelled);
        }

        /// <summary>메시지를 보여 주고 사용자의 선택을 기다린다. 수락(재시도)을 고르면 true. 팝업을 열지 못하면 false.</summary>
        /// <param name="declineLabel">거절 버튼 문구. Boot 는 종료, 챕터 진입은 취소다.</param>
        /// <param name="confirmLabel">수락 버튼 문구. 기본은 재시도. 수집 동의처럼 다른 질문에도 쓴다.</param>
        /// <param name="title">제목. 기본은 오류.</param>
        public static async Awaitable<bool> AskRetryAsync(string message, CancellationToken cancellationToken, string declineLabel = "종료",
            string confirmLabel = "재시도", string title = "오류")
        {
            var manager = UIManager.Instance;
            if (manager == null)
                return false;

            var popup = await manager.OpenAsync<ErrorPopup>(cancellationToken);
            if (popup == null)
                return false;

            // 예전 프리팹은 제목이 연결돼 있지 않다. 이름으로 찾는다.
            var titleText = popup._title != null ? popup._title : popup.transform.Find("Panel/Title")?.GetComponent<TMP_Text>();
            if (titleText != null) titleText.text = title;
            popup._message.text = message;
            popup._quitButton.GetComponentInChildren<TMP_Text>(true).text = declineLabel;
            var confirmText = popup._retryButton.GetComponentInChildren<TMP_Text>(true);
            if (confirmText != null) confirmText.text = confirmLabel;
            var result = await popup.WaitForCloseAsync();
            return result.IsConfirmed;
        }
    }
}
