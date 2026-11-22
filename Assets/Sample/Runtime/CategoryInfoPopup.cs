using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>아직 테스트 창이 없는 카테고리의 상태를 보여 주는 팝업.</summary>
    public sealed class CategoryInfoPopup : UIPopup
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _body;
        [SerializeField] private Button _closeButton;

        private void Awake() => _closeButton.onClick.AddListener(Close);

        public void Show(string categoryId)
        {
            _title.text = SampleCategories.NameOf(categoryId);
            _body.text = $"{SampleCategories.Describe(categoryId)}\n\n" +
                         "이 카테고리는 아직 뼈대 단계라 테스트할 기능이 없습니다.\n" +
                         "카테고리 모듈과 제공사가 들어오는 마일스톤에서 테스트 창을 추가합니다.";
        }
    }
}
