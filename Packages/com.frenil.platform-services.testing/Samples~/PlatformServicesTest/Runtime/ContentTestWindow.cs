// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_CONTENT
using System;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Content;
using Frenil.PlatformServices.Content.Fake;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 리소스 카테고리 테스트 창. 카탈로그 확인, 라벨 받기(진행률, 이어 받기), 캐시 지우기, 로드와 반환, 보유 수를 보여 준다(SPEC 6.7).
    /// 시나리오는 fake 제공사일 때만 적용된다.
    /// </summary>
    public sealed class ContentTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private Button _checkButton;
        [SerializeField] private Button _downloadBootButton;
        [SerializeField] private Button _downloadChapterButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _loadCloseButton;
        [SerializeField] private Button _releaseButton;
        [SerializeField] private Button _clearCacheButton;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private ContentHandleSet _assets;
        private bool _busy;
        private float _nextRefresh;
        private string _progress = "-";

        private void Awake()
        {
            _checkButton.onClick.AddListener(() => _ = RunAsync(CheckAsync));
            _downloadBootButton.onClick.AddListener(() => _ = RunAsync(() => DownloadAsync(ContentEdgeCaseScenarios.BootLabel)));
            _downloadChapterButton.onClick.AddListener(() => _ = RunAsync(() => DownloadAsync(ContentEdgeCaseScenarios.ChapterLabel)));
            _loadButton.onClick.AddListener(() => _ = RunAsync(LoadAsync));
            _loadCloseButton.onClick.AddListener(LoadAndClose);
            _releaseButton.onClick.AddListener(ReleaseAll);
            _clearCacheButton.onClick.AddListener(ClearCache);
            _resetButton.onClick.AddListener(ResetScenario);
            _closeButton.onClick.AddListener(Close);
            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _assets ??= PlatformContent.Service.CreateHandleSet("ContentTestWindow");
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = ContentEdgeCaseScenarios.IsFake
                ? "아래 목록에서 시나리오를 고르면 상황이 적용됩니다."
                : "<color=#ffb74d>리소스 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 버튼은 실제 제공사로 동작합니다.";
            Refresh();
        }

        private void OnDestroy() => _assets?.Dispose();

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        // ------------------------------------------------------------ 상태

        private void Refresh()
        {
            var service = PlatformContent.Service;
            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    제공사: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders));
            if (ContentEdgeCaseScenarios.IsFake)
            {
                _builder.Append("\nfake 모드: <color=#9ecbff>").Append(FakeContent.Mode).Append("</color>")
                    .Append(FakeContent.FailDownloadOnce ? "  · 다음 받기 끊김" : string.Empty)
                    .Append(FakeContent.FailLoads ? "  · 로드 실패" : string.Empty)
                    .Append(FakeContent.LoadDelaySeconds > 0f ? $"  · 로드 지연 {FakeContent.LoadDelaySeconds:0.#}초" : string.Empty);
                _builder.Append("\n받은 양: 시작 ").Append(ByteFormat.Format(FakeContent.DownloadedOf(ContentEdgeCaseScenarios.BootLabel)))
                    .Append(" · 챕터 ").Append(ByteFormat.Format(FakeContent.DownloadedOf(ContentEdgeCaseScenarios.ChapterLabel)))
                    .Append("    카탈로그 확인 ").Append(FakeContent.CatalogChecks).Append("회");
            }

            _builder.Append("\n라벨: 시작 ").Append(ContentEdgeCaseScenarios.BootLabel).Append(" · 챕터 ").Append(ContentEdgeCaseScenarios.ChapterLabel)
                .Append("    진행: ").Append(_progress);
            _builder.Append("\n보유 리소스 ").Append(ContentCounters.LiveAssets)
                .Append(" · 누적 로드 ").Append(ContentCounters.TotalAcquired)
                .Append(" · 늦은 결과 반환 ").Append(ContentCounters.StaleReleased);
            _info.text = _builder.ToString();

            var usable = service.IsSupported && !_busy;
            _checkButton.interactable = usable;
            _downloadBootButton.interactable = usable;
            _downloadChapterButton.interactable = usable;
            _loadButton.interactable = usable;
            _loadCloseButton.interactable = usable;
            _clearCacheButton.interactable = usable;
            _resetButton.interactable = ContentEdgeCaseScenarios.IsFake && !_busy;
        }

        // ------------------------------------------------------------ 버튼

        private async Awaitable CheckAsync()
        {
            _lastResult.text = "카탈로그 확인 중...";
            var check = await PlatformContent.Service.CheckAsync();
            if (check.IsSuccess)
            {
                var value = check.Value;
                SampleLog.Info($"리소스 확인: 카탈로그 갱신 {(value.CatalogUpdated ? "있음" : "없음")}, 받을 크기 {ByteFormat.Format(value.DownloadBytes)}");
                _lastResult.text = $"<color=#81c784>확인</color> 카탈로그 갱신 {(value.CatalogUpdated ? "있음" : "없음")}\n받을 크기 {ByteFormat.Format(value.DownloadBytes)}";
                return;
            }

            var cached = await PlatformContent.Service.HasCachedAsync();
            Fail("리소스 확인", check.Error, $"\n받아 둔 리소스로 시작: {(cached ? "<color=#81c784>가능</color>" : "<color=#ff8a80>불가</color>")}");
        }

        private async Awaitable DownloadAsync(string label)
        {
            var size = await PlatformContent.Service.GetDownloadSizeAsync(label);
            if (!size.IsSuccess)
            {
                Fail($"'{label}' 크기 확인", size.Error);
                return;
            }

            _lastResult.text = $"'{label}' 받는 중... (남은 {ByteFormat.Format(size.Value)})";
            var result = await PlatformContent.Service.DownloadAsync(label, p => _progress = ByteFormat.FormatProgress(p.DownloadedBytes, p.TotalBytes));
            if (!result.IsSuccess)
            {
                Fail($"'{label}' 받기", result.Error, "\n다시 받으면 받은 부분부터 잇습니다.");
                return;
            }

            SampleLog.Info($"리소스 받기 완료: {label} ({_progress})");
            _lastResult.text = $"<color=#81c784>받기 완료</color> {label}\n{_progress}";
        }

        private async Awaitable LoadAsync()
        {
            _lastResult.text = "로드 중...";
            var asset = await _assets.LoadAsync<TextAsset>(ContentEdgeCaseScenarios.SampleAddress);
            if (asset == null)
            {
                SampleLog.Error($"리소스 로드 실패: {ContentEdgeCaseScenarios.SampleAddress} (콘솔 경고 참고)");
                _lastResult.text = $"<color=#ff8a80>로드 실패</color> {ContentEdgeCaseScenarios.SampleAddress}";
                return;
            }

            SampleLog.Info($"리소스 로드: {ContentEdgeCaseScenarios.SampleAddress} = \"{asset.text}\"");
            _lastResult.text = $"<color=#81c784>로드</color> {ContentEdgeCaseScenarios.SampleAddress}\n\"{asset.text}\" · 보유 {ContentCounters.LiveAssets}";
        }

        /// <summary>다른 화면 묶음으로 로드를 시작하고 결과가 오기 전에 묶음을 반환한다. 화면이 닫히는 상황이다.</summary>
        private async void LoadAndClose()
        {
            var screen = PlatformContent.Service.CreateHandleSet("ClosingScreen");
            var before = ContentCounters.StaleReleased;
            var loading = screen.LoadAsync<TextAsset>(ContentEdgeCaseScenarios.SampleAddress);
            screen.Dispose();
            SampleLog.Info("로드를 시작한 화면을 결과 전에 닫음");
            var asset = await loading;
            SampleLog.Info($"늦게 도착한 결과: {(asset == null ? "null(반환됨)" : "받음")} · 늦은 결과 반환 +{ContentCounters.StaleReleased - before}");
            _lastResult.text = $"화면을 먼저 닫음 → 결과 {(asset == null ? "null" : "받음")}\n늦은 결과 반환 +{ContentCounters.StaleReleased - before} · 보유 {ContentCounters.LiveAssets}";
        }

        private void ReleaseAll()
        {
            _assets?.Dispose();
            _assets = PlatformContent.Service.CreateHandleSet("ContentTestWindow");
            SampleLog.Info($"창이 가진 리소스 반환 · 보유 {ContentCounters.LiveAssets}");
            _lastResult.text = $"모두 반환 · 보유 {ContentCounters.LiveAssets}";
        }

        private void ClearCache()
        {
            PlatformContent.Service.ClearCache(new[] { ContentEdgeCaseScenarios.BootLabel, ContentEdgeCaseScenarios.ChapterLabel });
            _progress = "-";
            SampleLog.Info("리소스 캐시 지움(시작, 챕터)");
            _lastResult.text = "캐시를 지웠습니다. 다음 확인부터 첫 실행과 같습니다.";
        }

        private void ResetScenario()
        {
            FakeContent.ResetScenario();
            FakeContent.Mode = FakeContentMode.PassThrough;
            _progress = "-";
            SampleLog.Info("리소스 시나리오 초기화(실제 Addressables 통과)");
        }

        private void Fail(string what, ServiceError error, string extra = "")
        {
            SampleLog.Error($"{what} 실패: {error}");
            _lastResult.text = $"<color=#ff8a80>{error.Kind}</color>{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}\n{error.Message}{extra}";
        }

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

        // ------------------------------------------------------------ 시나리오

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < ContentEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = ContentEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => ApplyScenario(scenario));
            }
        }

        private void ApplyScenario(ContentEdgeCaseScenario scenario)
        {
            if (!ContentEdgeCaseScenarios.IsFake)
            {
                _scenarioInfo.text = "<color=#ffb74d>리소스 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color>";
                return;
            }

            scenario.Apply();
            _progress = "-";
            SampleLog.Info($"리소스 시나리오 적용: [{scenario.Code}] {scenario.Title}");
            _scenarioInfo.text = $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}";
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class ContentTestWindow : UIWindow
    {
    }
}
#endif