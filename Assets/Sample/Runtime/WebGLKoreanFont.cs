using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// WebGL에서만, Unity 기본 글꼴(LegacyRuntime)을 쓰는 Text를 한글 글꼴로 바꾼다.
    /// 창과 목록이 실행 중에 생기므로 짧은 간격으로 새 Text를 찾아 바꾼다. 다른 플랫폼은 OS 글꼴 대체가 있어 아무것도 하지 않는다.
    /// </summary>
    public sealed class WebGLKoreanFont : MonoBehaviour
    {
        private const float ScanInterval = 0.25f;

        private Font _korean;
        private float _nextScan;

#if UNITY_WEBGL && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var settings = Resources.Load<SampleFontSettings>(SampleFontSettings.ResourcePath);
            if (settings == null || settings.Korean == null) return;

            var go = new GameObject("Sample.WebGLKoreanFont") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<WebGLKoreanFont>()._korean = settings.Korean;
        }
#endif

        private void Update()
        {
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + ScanInterval;

            foreach (var text in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (text.font == _korean) continue;
                if (text.font == null || text.font.name == "LegacyRuntime") text.font = _korean;
            }
        }
    }
}
