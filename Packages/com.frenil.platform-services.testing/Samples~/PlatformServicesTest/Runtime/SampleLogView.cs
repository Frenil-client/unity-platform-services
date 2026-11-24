using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>SampleLog의 최근 줄을 Text에 보여 준다. 최신 줄이 위에 온다.</summary>
    public sealed class SampleLogView : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField] private int _visibleLines = 24;
        [SerializeField] private Button _clearButton;

        private readonly StringBuilder _builder = new StringBuilder();

        private void Awake()
        {
            if (_clearButton != null) _clearButton.onClick.AddListener(SampleLog.Clear);
        }

        private void OnEnable()
        {
            SampleLog.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => SampleLog.Changed -= Refresh;

        private void Refresh()
        {
            if (_text == null) return;

            _builder.Clear();
            var lines = SampleLog.Lines;
            var count = Mathf.Min(_visibleLines, lines.Count);
            for (var i = 0; i < count; i++)
            {
                _builder.AppendLine(lines[lines.Count - 1 - i]);
            }

            _text.text = _builder.Length == 0 ? "(기록 없음)" : _builder.ToString();
        }
    }
}
