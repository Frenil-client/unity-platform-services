using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 결제는 됐을 수 있으나 지급 확인 전(Pending)일 때 띄운다 (SPEC 6.4: 자동 재시도 3회 실패 → 유저가 재시도나 나중에 선택).
    /// 다시 시도 = Confirmed, 나중에 = Cancelled.
    /// </summary>
    public sealed class PurchasePendingPopup : UIPopup
    {
        [SerializeField] private Text _message;
        [SerializeField] private Button _retryButton;
        [SerializeField] private Button _laterButton;

        private void Awake()
        {
            _retryButton.onClick.AddListener(CloseConfirmed);
            _laterButton.onClick.AddListener(CloseCancelled);
        }

        public void Show(string productId, int pendingCount)
        {
            _message.text =
                $"'{productId}' 결제 확인 중입니다.\n확인되면 지급됩니다.\n\n대기 중인 구매 {pendingCount}건\n" +
                "지금 다시 확인하거나, 다음 실행 때 자동으로 확인합니다.";
        }
    }
}
