// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_ANALYTICS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Analytics.Fake;
using Frenil.PlatformServices.Analytics.LocalLog;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 분석 카테고리 테스트 창. 수집 동의, 스키마 검사, 제공사마다 결과(동시 전송)를 SPEC 6.2 흐름대로 확인한다.
    /// 광고·결제·계정이 내보내는 공통 이벤트도 전송 결과 알림(Tracked)으로 함께 기록한다.
    /// </summary>
    public sealed class AnalyticsTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private Button _grantButton;
        [SerializeField] private Button _denyButton;
        [SerializeField] private Button _resetConsentButton;
        [SerializeField] private Button _trackButton;
        [SerializeField] private Button _unknownButton;
        [SerializeField] private Button _wrongTypeButton;
        [SerializeField] private Button _checkButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _clearLogButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private IAnalyticsService _subscribed;
        private bool _busy;
        private float _nextRefresh;
        private int _stage;

        private static string LogPath => LocalLogAnalyticsProvider.DefaultPath("events.jsonl");

        private void Awake()
        {
            _grantButton.onClick.AddListener(() => SetConsent(ConsentState.Granted));
            _denyButton.onClick.AddListener(() => SetConsent(ConsentState.Denied));
            _resetConsentButton.onClick.AddListener(() => SetConsent(ConsentState.Unknown));
            _trackButton.onClick.AddListener(() => _ = TrackAsync(SampleAnalytics.StageCleared, SampleAnalytics.StageParams(++_stage)));
            _unknownButton.onClick.AddListener(() => _ = TrackAsync("stage_clear", SampleAnalytics.StageParams(1)));
            _wrongTypeButton.onClick.AddListener(() => _ = TrackAsync(SampleAnalytics.StageCleared, new Dictionary<string, object> { { "stage", "one" } }));
            _checkButton.onClick.AddListener(CheckMappings);
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));
            _clearLogButton.onClick.AddListener(ClearLog);
            _closeButton.onClick.AddListener(Close);
            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 보내지 않았습니다.";
            _scenarioInfo.text = "아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n적용은 앱 재시작과 같아서 동의 상태를 다시 읽고 자동 로그인합니다.";
            Refresh();
        }

        private void OnDestroy()
        {
            if (_subscribed != null) _subscribed.Tracked -= OnTracked;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        // ------------------------------------------------------------ 상태

        private void Refresh()
        {
            var service = PlatformAnalytics.Service;
            EnsureSubscribed(service);

            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    제공사: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders));
            _builder.Append("\n수집 동의: ").Append(ConsentText(service.Consent))
                .Append("    버린 이벤트: ").Append(service.DroppedCount)
                .Append("    사용자 ID: ").Append(PlatformServices.Player.PlayerId ?? "없음");

            _builder.Append("\n받은 이벤트  ");
            foreach (var id in FakeAnalyticsProvider.Ids)
            {
                var fake = FakeAnalyticsProvider.Latest(id);
                if (fake == null) continue;
                _builder.Append(id).Append(' ').Append(fake.Received.Count).Append("건")
                    .Append(fake.CollectionEnabled ? string.Empty : "(수집 꺼짐)").Append("   ");
            }

            _builder.Append("공통 이벤트 대기 ").Append(PlatformEvents.BacklogCount).Append("건");

            _builder.Append("\n<color=#9ecbff>local-log 마지막 줄</color>");
            foreach (var line in ReadTail(2)) _builder.Append("\n<size=18>").Append(Shorten(line)).Append("</size>");
            _info.text = _builder.ToString();

            var ready = service.IsSupported && service.State == ServiceState.Ready;
            _grantButton.interactable = ready && service.Consent != ConsentState.Granted;
            _denyButton.interactable = ready && service.Consent != ConsentState.Denied;
            _resetConsentButton.interactable = ready && service.Consent != ConsentState.Unknown;
            _trackButton.interactable = ready;
            _unknownButton.interactable = ready;
            _wrongTypeButton.interactable = ready;
            _checkButton.interactable = service.IsSupported;
            _restartButton.interactable = !_busy;
        }

        private static string ConsentText(ConsentState state)
        {
            switch (state)
            {
                case ConsentState.Granted: return "<color=#81c784>동의함</color>";
                case ConsentState.Denied: return "<color=#ff8a80>거절</color>";
                default: return "<color=#ffb74d>묻기 전</color>";
            }
        }

        private static IEnumerable<string> ReadTail(int count)
        {
            try
            {
                if (!File.Exists(LogPath)) return new[] { "(파일 없음)" };
                var lines = File.ReadAllLines(LogPath);
                var start = Math.Max(0, lines.Length - count);
                return lines.Length == 0 ? new[] { "(비어 있음)" } : lines.Skip(start).ToArray();
            }
            catch (Exception e)
            {
                return new[] { "(읽기 실패: " + e.Message + ")" };
            }
        }

        private static string Shorten(string line) => line.Length <= 110 ? line : line.Substring(0, 107) + "...";

        /// <summary>서비스는 시나리오 적용과 재시작 때 새로 만들어진다. 전송 결과 알림을 새 서비스에 다시 건다.</summary>
        private void EnsureSubscribed(IAnalyticsService service)
        {
            if (ReferenceEquals(service, _subscribed)) return;
            if (_subscribed != null) _subscribed.Tracked -= OnTracked;
            _subscribed = service;
            _subscribed.Tracked += OnTracked;
        }

        private void OnTracked(TrackReport report)
        {
            if (report.Dropped)
            {
                SampleLog.Info($"분석 [{report.EventName}] 버림 (수집 동의 없음, 보관하지 않음)");
            }
            else if (report.Rejected)
            {
                SampleLog.Error($"분석 [{report.EventName}] 스키마 불일치로 보내지 않음: {string.Join(", ", report.Issues)}");
            }
            else
            {
                var parts = new List<string>();
                foreach (var p in report.Providers) parts.Add(ProviderText(p, false));
                SampleLog.Info($"분석 [{report.EventName}] {string.Join(" · ", parts)}");
            }

            if (_lastResult != null) _lastResult.text = Describe(report);
        }

        private static string ProviderText(ProviderTrackResult p, bool rich)
        {
            switch (p.Outcome)
            {
                case TrackOutcome.Sent:
                    return rich ? $"{p.ProviderId}: <color=#81c784>Sent</color> {p.ProviderEventName}" : $"{p.ProviderId} Sent";
                case TrackOutcome.SkippedNoMapping:
                    return rich ? $"{p.ProviderId}: <color=#ffb74d>매핑 없음, 건너뜀</color>" : $"{p.ProviderId} 매핑 없음";
                default:
                    var code = p.Error?.SdkCode == null ? string.Empty : $" ({p.Error.SdkCode})";
                    return rich ? $"{p.ProviderId}: <color=#ff8a80>Failed {p.Error?.Kind}{code}</color> {p.Error?.Message}" : $"{p.ProviderId} Failed {p.Error?.Kind}{code}";
            }
        }

        private static string Describe(TrackReport report)
        {
            if (report.Dropped) return $"<b>{report.EventName}</b>\n<color=#ffb74d>버림</color>: 수집 동의 전이거나 거절. 어떤 제공사로도 가지 않았고 나중에 보내지도 않습니다.";
            if (report.Rejected) return $"<b>{report.EventName}</b>\n<color=#ff8a80>스키마 불일치</color>: 어떤 제공사로도 보내지 않았습니다.\n{string.Join("\n", report.Issues)}";

            var builder = new StringBuilder();
            builder.Append("<b>").Append(report.EventName).Append("</b>  보낸 곳 ").Append(report.SentCount).Append('/').Append(report.Providers.Count);
            foreach (var p in report.Providers) builder.Append('\n').Append(ProviderText(p, true));
            return builder.ToString();
        }

        // ------------------------------------------------------------ 버튼

        private static void SetConsent(ConsentState state)
        {
            PlatformAnalytics.Service.SetConsent(state);
            SampleLog.Info($"수집 동의: {state} (저장, 다음 실행에도 남음)");
        }

        private async Awaitable TrackAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            try
            {
                _lastResult.text = $"<b>{eventName}</b> 보내는 중...";
                SampleLog.Info($"분석 이벤트 요청: {eventName}");
                await PlatformAnalytics.Service.TrackAsync(eventName, parameters);
            }
            catch (Exception e)
            {
                SampleLog.Error("분석 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        private void CheckMappings()
        {
            var report = PlatformAnalytics.Service.CheckMappings();
            var builder = new StringBuilder("<b>매핑 검사</b>");
            var total = 0;
            foreach (var pair in report)
            {
                total += pair.Value.Count;
                builder.Append('\n').Append(pair.Key).Append(": ");
                if (pair.Value.Count == 0)
                {
                    builder.Append("<color=#81c784>문제 없음</color>");
                    continue;
                }

                foreach (var issue in pair.Value) builder.Append("\n  <color=#ffb74d>").Append(issue.Kind).Append("</color> ").Append(issue.EventName).Append(' ').Append(issue.Detail);
            }

            _lastResult.text = builder.ToString();
            if (total == 0) SampleLog.Info("매핑 검사: 모든 제공사 문제 없음");
            else
            {
                foreach (var pair in report)
                {
                    foreach (var issue in pair.Value) SampleLog.Error($"매핑 검사: {pair.Key} {issue.Kind} {issue.EventName}");
                }
            }
        }

        private static void ClearLog()
        {
            try
            {
                if (File.Exists(LogPath)) File.WriteAllText(LogPath, string.Empty);
                SampleLog.Info("local-log 파일을 비웠습니다.");
            }
            catch (Exception e)
            {
                SampleLog.Error("local-log 비우기 실패: " + e.Message);
            }
        }

        // ------------------------------------------------------------ 재시작, 시나리오

        private async Awaitable RunAsync(Func<Awaitable> action)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await action();
            }
            catch (Exception e)
            {
                SampleLog.Error("예외: " + e.Message);
                Debug.LogException(e);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Awaitable RestartAsync()
        {
            _lastResult.text = "앱 재시작 흉내 중...";
            SampleLog.Info("앱 재시작 흉내: 서비스를 다시 만들고 저장된 동의를 다시 읽음");
            await AnalyticsEdgeCaseScenarios.SimulateRestartAsync(() => EnsureSubscribed(PlatformAnalytics.Service));
            EnsureSubscribed(PlatformAnalytics.Service);
            SampleLog.Info($"앱 재시작 흉내: 수집 동의 {PlatformAnalytics.Service.Consent} · 제공사 {string.Join(", ", PlatformAnalytics.Service.ActiveProviders)}");
        }

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < AnalyticsEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = AnalyticsEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        private async Awaitable ApplyScenarioAsync(AnalyticsEdgeCaseScenario scenario)
        {
            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            SampleLog.Info($"분석 시나리오 적용: [{scenario.Code}] {scenario.Title}");
            // 다시 만든 서비스에 초기화 전에 구독해 자동 로그인의 login 기록까지 본다.
            var note = await AnalyticsEdgeCaseScenarios.ApplyAsync(scenario, () => EnsureSubscribed(PlatformAnalytics.Service));
            EnsureSubscribed(PlatformAnalytics.Service);
            _stage = 0;
            var service = PlatformAnalytics.Service;
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            SampleLog.Info($"분석 시나리오 적용 끝: {service.State} · 제공사 {(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders))} · 동의 {service.Consent}");
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class AnalyticsTestWindow : UIWindow
    {
    }
}
#endif
