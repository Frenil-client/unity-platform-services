using Frenil.PlatformServices.Achievements;
using LobbyFlow.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>업적 한 줄. 이름, 조건, 진행 막대, 상태(달성, 플랫폼 반영 대기).</summary>
    public sealed class AchievementRowView : MonoBehaviour
    {
        private static readonly Color Done = new(0.45f, 0.78f, 0.45f);
        private static readonly Color Going = new(0.26f, 0.42f, 0.70f);

        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private TMP_Text _state;
        [SerializeField] private RectTransform _fill;
        [SerializeField] private Image _fillImage;

        public void Set(AchievementState achievement)
        {
            _name.text = GameProgress.NameOf(achievement.Id);
            _hint.text = GameProgress.HintOf(achievement.Id);
            _state.text = achievement.Unlocked
                ? achievement.Pending ? "<color=#ffb74d>달성 · 반영 대기</color>" : "<color=#81c784>달성</color>"
                : $"{achievement.Progress} / {achievement.Target}";

            var ratio = achievement.Target <= 0 ? 0f : Mathf.Clamp01((float)achievement.Progress / achievement.Target);
            _fill.anchorMax = new Vector2(ratio, 1f);
            _fillImage.color = achievement.Unlocked ? Done : Going;
        }
    }
}
