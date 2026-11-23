using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>상점 한 줄. 상품 이름·가격·상태와 구매 버튼.</summary>
    public sealed class ShopRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Button _buyButton;
        [SerializeField] private TMP_Text _buyLabel;

        public Button BuyButton => _buyButton;

        public void Set(string label, string buyLabel, bool canBuy)
        {
            _label.text = label;
            _buyLabel.text = buyLabel;
            _buyButton.interactable = canBuy;
        }
    }
}
