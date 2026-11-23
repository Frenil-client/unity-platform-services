using UnityEngine;

namespace Frenil.PlatformServices.Analytics.LocalLog
{
    /// <summary>local-log 제공사 설정. 연결하지 않으면 기본값을 쓴다.</summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Analytics/Local Log Settings", fileName = "LocalLogAnalyticsSettings")]
    public sealed class LocalLogAnalyticsSettings : ProviderSettings
    {
        [Tooltip("persistentDataPath/PlatformServices/analytics 아래 파일 이름.")]
        [SerializeField] private string fileName = "events.jsonl";

        [Tooltip("이 크기를 넘으면 지금 파일을 .1로 옮기고 새로 쓴다(한 세대만 남긴다).")]
        [SerializeField] private int maxKilobytes = 1024;

        [Tooltip("개발 빌드에서 콘솔에도 한 줄씩 찍는다.")]
        [SerializeField] private bool echoToConsole;

        public string FileName => string.IsNullOrWhiteSpace(fileName) ? "events.jsonl" : fileName.Trim();

        public long MaxBytes => (maxKilobytes > 0 ? maxKilobytes : 1024) * 1024L;

        public bool EchoToConsole => echoToConsole;
    }
}
