// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_ACHIEVEMENTS
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Achievements.Fake;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>업적 엣지케이스 하나. 적용하면 서비스를 다시 만든다(앱 재시작). 초기화 전에 가짜 플랫폼을 설정한다.</summary>
    public sealed class AchievementEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;

        /// <summary>기기 기록과 가짜 플랫폼을 비운다.</summary>
        public bool Clear = true;

        public Action<FakeAchievementProvider> BeforeInit;

        /// <summary>초기화 뒤 가짜 플랫폼을 설정한다(초기화의 상태 받기는 정상으로 끝낸다).</summary>
        public Action<FakeAchievementProvider> AfterInit;

        /// <summary>초기화 전에 가짜 플랫폼 상태를 바꾼다(다른 기기 달성). 인자는 사용자 키.</summary>
        public Action<string> PlatformState;
    }

    /// <summary>
    /// 업적 카테고리 테스트 창. 기기 기록과 가짜 플랫폼을 나란히 보여 주고 달성, 진행도, 동기화로 SPEC 6.6 흐름을 확인한다.
    /// </summary>
    public sealed class AchievementsTestWindow : UIWindow
    {
        public static readonly IReadOnlyList<AchievementEdgeCaseScenario> Scenarios = new[]
        {
            new AchievementEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상 (기록 비움)",
                Steps = "적용 → '첫 구매 달성' → '광고 보기 +1' 5번",
                Expected = "달성은 한 번만 알림. 광고는 5번째에 달성. 플랫폼에 같은 값",
            },
            new AchievementEdgeCaseScenario
            {
                Code = "오프라인", Title = "오프라인 달성 → 다시 연결",
                Steps = "적용 → '첫 구매 달성' → '플랫폼 다시 연결' → '동기화'",
                Expected = "기기에서 달성(알림 한 번), 반영 대기 1. 다시 연결 뒤 동기화로 플랫폼 반영. 다시 알리지 않음",
                BeforeInit = p => p.Offline = true,
            },
            new AchievementEdgeCaseScenario
            {
                Code = "실패", Title = "플랫폼 반영 거절",
                Steps = "적용 → '스테이지 3 보고' → '플랫폼 다시 연결' → '앱 재시작 흉내'",
                Expected = "기기 기록 3/10, 반영 대기. 재시작 때 초기화 뒤 다시 보냄(대기 0)",
                BeforeInit = p => p.FailSet = true,
            },
            new AchievementEdgeCaseScenario
            {
                Code = "실패", Title = "플랫폼 응답 없음 (10초 제한)",
                Steps = "적용 → '첫 구매 달성' → 10초 기다림",
                Expected = "제한 시간 뒤 반영 대기로 남음. 기기에서는 달성",
                AfterInit = p => p.Hang = true,
            },
            new AchievementEdgeCaseScenario
            {
                Code = "다른 기기", Title = "다른 기기에서 달성함",
                Steps = "적용",
                Expected = "초기화 때 플랫폼 상태를 받아 기기도 달성으로 바뀜. 알림 없음",
                PlatformState = key => FakeAchievementPlatform.UnlockFromOtherDevice(key, "ACH_WIN_ONE_GAME", 1),
            },
            new AchievementEdgeCaseScenario
            {
                Code = "규칙", Title = "진행도 줄어드는 보고, 이미 달성 다시",
                Steps = "적용 → '스테이지 3 보고' → '스테이지 1 보고' → '첫 구매 달성' 2번",
                Expected = "3에서 1로 내려가지 않음. 두 번째 달성은 아무것도 안 함(알림 한 번)",
            },
            new AchievementEdgeCaseScenario
            {
                Code = "규칙", Title = "정의에 없는 업적",
                Steps = "적용 → '없는 업적'",
                Expected = "Sdk(ACH_UNKNOWN), 기록 안 함",
            },
            new AchievementEdgeCaseScenario
            {
                Code = "계정", Title = "계정 바뀜 (기록은 사용자마다)",
                Steps = "'첫 구매 달성' → 적용",
                Expected = "다른 SDK 계정으로 재시작하면 그 사용자의 기록(비어 있음). 이전 사용자 기록은 그대로",
                Clear = false,
                PlatformState = _ => FakeAuthAccountSwitch(),
            },
        };

        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private Button _unlockButton;
        [SerializeField] private Button _adButton;
        [SerializeField] private Button _stage3Button;
        [SerializeField] private Button _stage1Button;
        [SerializeField] private Button _unknownButton;
        [SerializeField] private Button _syncButton;
        [SerializeField] private Button _reconnectButton;
        [SerializeField] private Button _resetButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private IAchievementService _subscribed;
        private bool _busy;
        private float _nextRefresh;

        private static string PlayerKey => PlatformServices.Player.PlayerId ?? "_guest";

        private void Awake()
        {
            _unlockButton.onClick.AddListener(() => _ = RecordAsync("첫 구매 달성", s => s.UnlockAsync(SampleSaveData.FirstPurchase)));
            _adButton.onClick.AddListener(() => _ = RecordAsync("광고 보기 +1", s => s.IncrementAsync(SampleSaveData.WatchAds)));
            _stage3Button.onClick.AddListener(() => _ = RecordAsync("스테이지 3 보고", s => s.ReportProgressAsync(SampleSaveData.StageMaster, 3)));
            _stage1Button.onClick.AddListener(() => _ = RecordAsync("스테이지 1 보고", s => s.ReportProgressAsync(SampleSaveData.StageMaster, 1)));
            _unknownButton.onClick.AddListener(() => _ = RecordAsync("없는 업적", s => s.UnlockAsync("no_such_achievement")));
            _syncButton.onClick.AddListener(() => _ = RunAsync(SyncAsync));
            _reconnectButton.onClick.AddListener(Reconnect);
            _resetButton.onClick.AddListener(() => _ = RunAsync(ResetAsync));
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));
            _closeButton.onClick.AddListener(Close);
            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = IsFake ? "아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n적용은 앱 재시작과 같습니다." : NotFakeNote;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_subscribed != null) _subscribed.Unlocked -= OnUnlocked;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var service = PlatformAchievements.Service;
            EnsureSubscribed(service);

            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오 (이 플랫폼은 업적 없음)</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    제공사: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders));
            _builder.Append("\n사용자: ").Append(PlatformServices.Player.PlayerId ?? "_guest").Append("    반영 대기: ").Append(service.PendingCount);

            var fake = FakeAchievementProvider.Latest;
            if (fake != null && (fake.Offline || fake.FailSet || fake.Hang)) _builder.Append("    <color=#ffb74d>플랫폼 ").Append(fake.Offline ? "오프라인" : fake.Hang ? "응답 없음" : "반영 거절").Append("</color>");

            // 플랫폼 쪽 상태는 가짜 플랫폼일 때만 여기서 읽는다. Steam은 Steam 오버레이의 업적 목록에서 본다.
            var platform = IsFake ? FakeAchievementPlatform.Of(PlayerKey) : null;
            foreach (var state in service.All)
            {
                _builder.Append("\n").Append(state.Unlocked ? "<color=#81c784>■</color> " : "□ ").Append(state.Id)
                    .Append("  기기 ").Append(state.Progress).Append('/').Append(state.Target)
                    .Append(state.Pending ? " <color=#ffb74d>(반영 대기)</color>" : string.Empty);
                if (platform == null) continue;

                var definition = FindDefinition(state.Id);
                platform.TryGetValue(definition?.PlatformId ?? state.Id, out var remote);
                _builder.Append("  · 플랫폼 ").Append(remote.progress).Append(remote.unlocked ? " 달성" : string.Empty);
            }

            _info.text = _builder.ToString();

            var ready = service.IsSupported && service.State == ServiceState.Ready;
            foreach (var button in new[] { _unlockButton, _adButton, _stage3Button, _stage1Button, _unknownButton, _syncButton, _resetButton }) button.interactable = ready && !_busy;
            _reconnectButton.interactable = fake != null && (fake.Offline || fake.FailSet || fake.Hang);
            _restartButton.interactable = !_busy;
        }

        private static AchievementDefinition FindDefinition(string id)
        {
            foreach (var d in SampleSaveData.Achievements)
            {
                if (d.Id == id) return d;
            }

            return null;
        }

        private void EnsureSubscribed(IAchievementService service)
        {
            if (ReferenceEquals(service, _subscribed)) return;
            if (_subscribed != null) _subscribed.Unlocked -= OnUnlocked;
            _subscribed = service;
            _subscribed.Unlocked += OnUnlocked;
        }

        private static void OnUnlocked(AchievementState state) => SampleLog.Info($"업적 달성 알림: {state.Id}");

        // ------------------------------------------------------------ 버튼

        private async Awaitable RecordAsync(string label, Func<IAchievementService, Awaitable<Result<AchievementState>>> call)
        {
            await RunAsync(async () =>
            {
                _lastResult.text = label + " 중...";
                var result = await call(PlatformAchievements.Service);
                if (result.IsSuccess)
                {
                    var state = result.Value;
                    SampleLog.Info($"{label}: {state.Id} {state.Progress}/{state.Target}{(state.Unlocked ? " 달성" : string.Empty)}{(state.Pending ? " · 반영 대기" : " · 플랫폼 반영")}");
                    _lastResult.text = $"<b>{label}</b>\n{state.Id} {state.Progress}/{state.Target}{(state.Unlocked ? "  <color=#81c784>달성</color>" : string.Empty)}\n{(state.Pending ? "<color=#ffb74d>기기에 기록, 플랫폼 반영 대기</color>" : "플랫폼까지 반영")}";
                    return;
                }

                var error = result.Error;
                SampleLog.Error($"{label} 실패: {error}");
                _lastResult.text = $"<color=#ff8a80>{error.Kind}</color>{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}\n{error.Message}";
            });
        }

        private async Awaitable SyncAsync()
        {
            var sent = await PlatformAchievements.Service.SyncAsync();
            SampleLog.Info($"업적 동기화: {sent}건 반영 · 남은 대기 {PlatformAchievements.Service.PendingCount}");
            _lastResult.text = $"동기화: {sent}건 반영했습니다.";
        }

        private async Awaitable ResetAsync()
        {
            var result = await PlatformAchievements.Service.ResetAllAsync();
            SampleLog.Info(result.IsSuccess ? "업적 모두 초기화 (개발용)" : "업적 초기화 실패: " + result.Error);
        }

        private static void Reconnect()
        {
            FakeAchievementProvider.Latest?.ResetScenario();
            SampleLog.Info("가짜 업적 플랫폼 다시 연결. '동기화'로 대기 중인 업적을 보내세요.");
        }

        private static void FakeAuthAccountSwitch()
        {
#if PS_SAMPLE_HAS_AUTH
            Frenil.PlatformServices.Auth.Fake.FakeAuthProvider.SwitchAccount("other-" + Guid.NewGuid().ToString("N").Substring(0, 6));
#else
            SampleLog.Error("계정 카테고리 패키지가 없어 계정 바뀜을 흉내 낼 수 없습니다.");
#endif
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
            SampleLog.Info("앱 재시작 흉내: 업적 서비스를 다시 만들고 대기 중인 반영을 다시 보냄");
            await RebuildAsync(null, null, false, null);
            SampleLog.Info($"앱 재시작 흉내: 반영 대기 {PlatformAchievements.Service.PendingCount}");
        }

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < Scenarios.Count; i++)
            {
                var scenario = Scenarios[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        // 시나리오는 가짜 플랫폼을 직접 조작한다. 실제 제공사(steam 등)에는 걸리지 않는다.
        private static bool IsFake => PlatformAchievements.Service.ActiveProviders.Contains(FakeAchievementProvider.Id);

        private static string NotFakeNote =>
            $"<color=#ffb74d>업적 제공사가 fake가 아니라({string.Join(", ", PlatformAchievements.Service.ActiveProviders)}) 시나리오를 적용할 수 없습니다.</color> 버튼은 실제 제공사로 동작합니다.";

        private async Awaitable ApplyScenarioAsync(AchievementEdgeCaseScenario scenario)
        {
            if (!IsFake)
            {
                _scenarioInfo.text = NotFakeNote;
                return;
            }

            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            SampleLog.Info($"업적 시나리오 적용: [{scenario.Code}] {scenario.Title}");
            var note = await RebuildAsync(scenario.BeforeInit, scenario.PlatformState, scenario.Clear, scenario.AfterInit);
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            SampleLog.Info($"업적 시나리오 적용 끝: {PlatformAchievements.Service.State} · 사용자 {PlatformServices.Player.PlayerId} · 반영 대기 {PlatformAchievements.Service.PendingCount}");
        }

        /// <summary>
        /// 서비스를 다시 만든다(앱 재시작). 사용자 ID는 자동 로그인으로 정해지므로, 기록 비우기와 플랫폼 상태 설정은
        /// 지난 사용자 키로 미리 하고 계정이 바뀌는 시나리오는 PlatformState에서 SDK 계정을 바꾼다.
        /// </summary>
        private async Awaitable<string> RebuildAsync(Action<FakeAchievementProvider> beforeInit, Action<string> platformState, bool clear, Action<FakeAchievementProvider> afterInit)
        {
            var previousKey = PlayerKey;
            if (clear)
            {
                SampleBackend.AchievementRecords.Save(previousKey, string.Empty);
                FakeAchievementPlatform.Reset(previousKey);
            }

            PlatformAchievements.Configure(SampleSaveData.Achievements, SampleBackend.AchievementRecords);
            SampleBackend.ConfigureAuth();
            var before = FakeAchievementProvider.Latest;
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            EnsureSubscribed(PlatformAchievements.Service);
            var fake = FakeAchievementProvider.Latest;
            if (fake == null || ReferenceEquals(fake, before))
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId();
                return "<color=#ffb74d>업적 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 이 플랫폼 프로필에 업적이 없으면 미지원이 정상입니다.";
            }

            fake.ResetScenario();
            beforeInit?.Invoke(fake);
            platformState?.Invoke(previousKey);
            var init = await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            afterInit?.Invoke(fake);
            return init.IsSuccess ? string.Empty : $"초기화: {init.Error}";
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class AchievementsTestWindow : UIWindow
    {
    }
}
#endif
