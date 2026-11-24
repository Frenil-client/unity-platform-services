// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_ADS
using System;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Ads.Fake;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 광고 카테고리 테스트 창. 광고 위치를 정하고 불러오기, 보상형 표시, 보상 지급을 실행한다.
    /// 가운데 시나리오 목록에서 엣지케이스를 골라 적용하면 fake 제공사와 가짜 서버가 그 상황이 된다 (모의 실패).
    /// </summary>
    public sealed class AdsTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private InputField _placement;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _showButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;
        [SerializeField] private Button _showTwiceButton;
        [SerializeField] private Button _expireButton;
        [SerializeField] private Button _processPendingButton;
        [SerializeField] private Button _restartButton;

        [Header("실제 SDK 교차 검증")]
        [SerializeField] private Button _failFirstButton;
        [SerializeField] private Button _failSecondButton;
        [SerializeField] private Button _swapButton;

        private readonly StringBuilder _builder = new StringBuilder();
        private bool _busy;
        private float _nextRefresh;

        private string Placement => string.IsNullOrWhiteSpace(_placement.text) ? "reward_daily" : _placement.text.Trim();

        private void Awake()
        {
            _loadButton.onClick.AddListener(() => _ = RunAsync(LoadAsync));
            _showButton.onClick.AddListener(() => _ = RunAsync(ShowAsync));
            _closeButton.onClick.AddListener(Close);

            _showTwiceButton.onClick.AddListener(() => _ = RunAsync(ShowTwiceAsync));
            _expireButton.onClick.AddListener(ExpireLoadedAds);
            _processPendingButton.onClick.AddListener(() => _ = RunAsync(ProcessPendingAsync));
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));

            _failFirstButton.onClick.AddListener(() => _ = RunAsync(() => CrossCheckAsync(RealSdkCrossCheck.ToggleFailAsync(0))));
            _failSecondButton.onClick.AddListener(() => _ = RunAsync(() => CrossCheckAsync(RealSdkCrossCheck.ToggleFailAsync(1))));
            _swapButton.onClick.AddListener(() => _ = RunAsync(() => CrossCheckAsync(RealSdkCrossCheck.SwapFirstTwoAsync())));

            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = "왼쪽 아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n지금은 프로필 설정 그대로입니다.";
            RefreshInfo();
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            RefreshInfo();
        }

        // ------------------------------------------------------------ 상태

        private void RefreshInfo()
        {
            var ads = PlatformAds.Service;
            var rewards = PlatformAds.Rewards;
            var server = SampleBackend.AdRewards;

            _builder.Clear();
            _builder.Append("지원: ").Append(ads.IsSupported ? "예" : "<color=#ffb74d>아니오</color>");
            _builder.Append("    상태: ").Append(ads.State);
            _builder.Append("    '").Append(Placement).Append("' 준비됨: ")
                .Append(ads.IsReady(Placement) ? "<color=#81c784>예</color>" : "아니오");
            _builder.Append('\n').Append(RealSdkCrossCheck.Describe(ads, Placement));
            _builder.Append("\n대기 보상: ").Append(rewards == null ? "-" : rewards.Pending.Count.ToString())
                .Append("건    서버 지급 ").Append(server.GrantCount).Append(" / 요청 ").Append(server.RequestCount);
            _builder.Append("\n사용자: ").Append(PlatformServices.Player.PlayerId ?? "<color=#ffb74d>없음</color>");
            _info.text = _builder.ToString();

            var interactable = !_busy && ads.IsSupported;
            _loadButton.interactable = interactable;
            _showButton.interactable = interactable;
            _showTwiceButton.interactable = interactable;
            _processPendingButton.interactable = !_busy && rewards != null;
            _restartButton.interactable = !_busy;

            var entries = RealSdkCrossCheck.Entries();
            UpdateFailButton(_failFirstButton, entries, 0);
            UpdateFailButton(_failSecondButton, entries, 1);
            _swapButton.interactable = !_busy && entries.Count >= 2;
        }

        private void UpdateFailButton(Button button, System.Collections.Generic.IReadOnlyList<ProviderEntry> entries, int rank)
        {
            var entry = rank < entries.Count ? entries[rank] : null;
            button.interactable = !_busy && RealSdkCrossCheck.CanFail(entry);

            var label = button.GetComponentInChildren<Text>(true);
            if (label == null) return;
            if (entry == null) label.text = $"{rank + 1}순위 없음";
            else if (!RealSdkCrossCheck.CanFail(entry)) label.text = $"{rank + 1}순위 {entry.ProviderId} (fake)";
            else label.text = RealSdkCrossCheck.IsFailing(entry)
                ? $"{rank + 1}순위 {entry.ProviderId} 복구"
                : $"{rank + 1}순위 {entry.ProviderId} 실패시키기";
        }

        private async Awaitable CrossCheckAsync(Awaitable<string> action)
        {
            _lastResult.text = "서비스를 다시 만드는 중...";
            var message = await action;
            SampleLog.Info("교차 검증: " + message);
            _lastResult.text = message + "\n\n불러오기 → 보상형 표시로 확인하세요.";
        }

        /// <summary>버튼 동작 하나를 실행한다. 진행 중에는 다른 동작을 받지 않고, 예외는 기록에 남긴다.</summary>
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

        // ------------------------------------------------------------ 기본 동작

        private async Awaitable LoadAsync()
        {
            var placement = Placement;
            _lastResult.text = "불러오는 중...";
            var result = await PlatformAds.Service.LoadAsync(placement);
            if (result.IsSuccess) SampleLog.Info($"광고 불러오기 성공 ({placement})");
            else SampleLog.Error($"광고 불러오기 실패 ({placement}): {result.Error}");
            _lastResult.text = result.IsSuccess ? "불러오기 성공" : Format(result.Error);
        }

        private async Awaitable ShowAsync()
        {
            _lastResult.text = "광고 표시 중...";
            await HandleShowAsync(await PlatformAds.Service.ShowRewardedAsync(Placement));
        }

        /// <summary>표시 결과를 보여 주고, 끝까지 봤으면 서버에 보상을 요청한다.</summary>
        private async Awaitable HandleShowAsync(Result<AdShowResult> result)
        {
            var placement = Placement;
            if (!result.IsSuccess)
            {
                SampleLog.Error($"광고 표시 실패 ({placement}): {result.Error}");
                _lastResult.text = Format(result.Error);
                return;
            }

            var shown = result.Value;
            var outcome = shown.Outcome == AdShowOutcome.Completed ? "끝까지 시청 (보상 요청 대상)" : "중간에 닫음 (보상 없음)";
            SampleLog.Info($"광고 표시: {shown.ProviderId} · {outcome} · 시도 {string.Join(" > ", shown.TriedProviders)}");
            var summary =
                $"표시한 제공사: <b>{shown.ProviderId}</b>\n결과: {outcome}\n시도 순서: {string.Join(" > ", shown.TriedProviders)}\n시청 ID: {shown.WatchId}";
            _lastResult.text = summary;

            if (shown.Outcome != AdShowOutcome.Completed) return;

            // 서버가 지급을 확인한 뒤에만 보상을 보여 준다 (SPEC 6.3).
            _lastResult.text = summary + "\n보상: 서버 확인 중...";
            var claim = await PlatformAds.ClaimRewardAsync(shown);
            _lastResult.text = summary + "\n보상: " + DescribeClaim(claim);
            if (claim.IsSuccess) SampleLog.Info($"광고 보상 지급: {claim.Value.Amount}{(claim.Value.AlreadyGranted ? " (이미 지급됨)" : string.Empty)}");
            else SampleLog.Error("광고 보상: " + claim.Error);
        }

        // ------------------------------------------------------------ 엣지케이스 동작

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < AdEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = AdEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        private async Awaitable ApplyScenarioAsync(AdEdgeCaseScenario scenario)
        {
            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            var note = await AdEdgeCaseScenarios.ApplyAsync(scenario);
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            _lastResult.text = "시나리오를 적용했습니다. 순서대로 눌러 보세요.";
            SampleLog.Info($"시나리오 적용: [{scenario.Code}] {scenario.Title}");
        }

        /// <summary>표시를 거의 동시에 두 번 요청한다. 두 번째는 진행 중 표시 때문에 거절돼야 한다.</summary>
        private async Awaitable ShowTwiceAsync()
        {
            _lastResult.text = "광고 표시 중... (두 번 요청)";
            var ads = PlatformAds.Service;
            var first = ads.ShowRewardedAsync(Placement);
            if (first.GetAwaiter().IsCompleted)
            {
                SampleLog.Info("첫 표시가 바로 끝나 동시 요청이 아닙니다. '표시 중 다시 표시' 시나리오를 먼저 적용하세요.");
                await HandleShowAsync(await first);
                return;
            }

            var second = await ads.ShowRewardedAsync(Placement);
            if (second.IsSuccess) SampleLog.Error($"두 번째 표시 요청이 성공해 광고가 겹쳤습니다 ({second.Value.ProviderId})");
            else SampleLog.Info("두 번째 표시 요청 거절: " + second.Error);
            await HandleShowAsync(await first);
        }

        private void ExpireLoadedAds()
        {
            var expired = 0;
            foreach (var id in PlatformAds.Service.ActiveProviders)
            {
                var fake = FakeAdProvider.Latest(id);
                if (fake == null || !fake.IsReady(Placement)) continue;
                fake.Expire(Placement);
                expired++;
            }

            SampleLog.Info($"불러온 광고 만료: fake 제공사 {expired}개");
            _lastResult.text = expired == 0 ? "만료시킬 광고가 없습니다 (먼저 불러오기)." : $"fake 제공사 {expired}개의 광고를 만료시켰습니다.";
        }

        private async Awaitable ProcessPendingAsync()
        {
            var rewards = PlatformAds.Rewards;
            var before = rewards.Pending.Count;
            _lastResult.text = $"대기 보상 {before}건 재요청 중...";
            var granted = await rewards.ProcessPendingAsync();
            SampleLog.Info($"대기 보상 재요청: {before}건 중 {granted}건 지급 확인");
            _lastResult.text = $"대기 보상 재요청: {before}건 중 {granted}건 지급 확인, 남은 대기 {rewards.Pending.Count}건";
        }

        private async Awaitable RestartAsync()
        {
            _lastResult.text = "앱 재시작 흉내 중...";
            var granted = await AdEdgeCaseScenarios.SimulateRestartAsync();
            SampleLog.Info($"앱 재시작 흉내 완료: 대기 보상 {granted}건 지급 확인");
            _lastResult.text = $"앱 재시작 흉내: 디스크 대기열에서 {granted}건 지급 확인. 시나리오 설정은 프로필 값으로 돌아갔습니다.";
        }

        // ------------------------------------------------------------ 표시 문장

        private static string DescribeClaim(Result<AdRewardGrant> claim)
        {
            if (claim.IsSuccess)
            {
                return claim.Value.AlreadyGranted
                    ? $"<color=#81c784>지급됨 {claim.Value.Amount}</color> (이전 요청에서 이미 지급, 응답만 유실됐던 경우)"
                    : $"<color=#81c784>지급됨 {claim.Value.Amount}</color>";
            }

            switch (claim.Error.Kind)
            {
                case ErrorKind.Pending: return "<color=#ffb74d>확인 중</color>. 확인되면 지급됩니다 (대기열에 남음)";
                case ErrorKind.Backend: return $"<color=#ff8a80>서버 거절</color> ({claim.Error.SdkCode})";
                default: return $"<color=#ff8a80>{claim.Error.Kind}</color> {claim.Error.Message}";
            }
        }

        private static string Format(ServiceError error)
        {
            var provider = error.ProviderId == null ? string.Empty : $"\n제공사: {error.ProviderId}";
            var code = error.SdkCode == null ? string.Empty : $"\nSDK 코드: {error.SdkCode}";
            return $"<color=#ff8a80>{error.Kind}</color>\n{error.Message}{provider}{code}";
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class AdsTestWindow : UIWindow
    {
    }
}
#endif
