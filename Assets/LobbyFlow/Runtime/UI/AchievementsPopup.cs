using System.Collections.Generic;
using Frenil.PlatformServices.Achievements;
using LobbyFlow.Platform;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 업적 목록. 기기에 먼저 기록하고 플랫폼(Steam 등)에 반영한다. 반영하지 못한 업적은 "반영 대기"로 보이고 다음 접속 때 다시 보낸다.
    /// </summary>
    public sealed class AchievementsPopup : UIPopup
    {
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private RectTransform _list;
        [SerializeField] private AchievementRowView _rowTemplate;
        [SerializeField] private Button _closeButton;

        private readonly List<AchievementRowView> _rows = new();
        private float _nextRefresh;

        private void Awake()
        {
            _rowTemplate.gameObject.SetActive(false);
            _closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpened() => Refresh();

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            Refresh();
        }

        private void Refresh()
        {
            var service = PlatformAchievements.Service;
            if (!service.IsSupported)
            {
                _summary.text = "이 플랫폼에는 업적이 없습니다.";
                return;
            }

            var all = GameProgress.AllAchievements;
            while (_rows.Count < all.Count)
            {
                var row = Instantiate(_rowTemplate, _list, false);
                row.gameObject.SetActive(true);
                _rows.Add(row);
            }

            var unlocked = 0;
            for (var i = 0; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(i < all.Count);
                if (i >= all.Count) continue;
                _rows[i].Set(all[i]);
                if (all[i].Unlocked) unlocked++;
            }

            _summary.text = $"달성 {unlocked} / {all.Count}" + (service.PendingCount > 0 ? $"  ·  <color=#ffb74d>플랫폼 반영 대기 {service.PendingCount}</color>" : string.Empty);
        }
    }
}
