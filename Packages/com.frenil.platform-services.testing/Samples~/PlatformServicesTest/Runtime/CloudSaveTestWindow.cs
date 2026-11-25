// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_CLOUDSAVE
using System;
using System.Linq;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.CloudSave.Fake;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 저장 카테고리 테스트 창. 기기 사본과 가짜 클라우드를 나란히 보여 주고 저장, 불러오기, 동기화로 SPEC 6.5 흐름을 확인한다.
    /// 저장 데이터는 "gems=N;stage=M"(형식 2)이다.
    /// </summary>
    public sealed class CloudSaveTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _syncButton;
        [SerializeField] private Button _deleteButton;
        [SerializeField] private Button _reconnectButton;
        [SerializeField] private Button _conflictChoiceButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private ICloudSaveService _subscribed;
        private ConflictChoice _conflictChoice = ConflictChoice.KeepLocal;
        private bool _busy;
        private float _nextRefresh;
        private int _gems;
        private int _stage = 1;

        private void Awake()
        {
            _saveButton.onClick.AddListener(() => _ = RunAsync(SaveAsync));
            _loadButton.onClick.AddListener(() => _ = RunAsync(LoadAsync));
            _syncButton.onClick.AddListener(() => _ = RunAsync(SyncAsync));
            _deleteButton.onClick.AddListener(() => _ = RunAsync(DeleteAsync));
            _reconnectButton.onClick.AddListener(Reconnect);
            _conflictChoiceButton.onClick.AddListener(ToggleConflictChoice);
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));
            _closeButton.onClick.AddListener(Close);
            BuildScenarioButtons();
            UpdateConflictLabel();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = IsFake ? "아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n적용은 앱 재시작과 같습니다." : NotFakeNote;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_subscribed != null) _subscribed.SlotChanged -= OnSlotChanged;
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        // ------------------------------------------------------------ 상태

        private static string PlayerKey => PlatformServices.Player.PlayerId ?? "_guest";

        private void Refresh()
        {
            var service = PlatformCloudSave.Service;
            EnsureSubscribed(service);

            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    제공사: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders))
                .Append(service.IsCloud ? " (클라우드)" : " (기기만)");
            _builder.Append("\n사용자: ").Append(PlatformServices.Player.PlayerId ?? "<color=#ffb74d>없음(_guest)</color>")
                .Append("    업로드 대기: ").Append(service.PendingUploadCount);

            var cloud = FakeCloudSaveProvider.Latest;
            if (cloud != null && (cloud.Offline || cloud.Hang || cloud.FailWrite))
            {
                _builder.Append("    <color=#ffb74d>").Append(cloud.Offline ? "클라우드 오프라인" : cloud.Hang ? "클라우드 응답 없음" : "클라우드 쓰기 실패").Append("</color>");
            }

            _builder.Append("\n<color=#9ecbff>사본</color>  ").Append(Describe(SafeRead(() => SampleBackend.SaveSlots.ReadMain(PlayerKey, SampleSaveData.Slot))));
            _builder.Append("\n<color=#9ecbff>백업</color>  ").Append(Describe(SafeRead(() => SampleBackend.SaveSlots.ReadBackup(PlayerKey, SampleSaveData.Slot))));
            _builder.Append("\n<color=#9ecbff>클라우드</color>  ").Append(!service.IsCloud ? "없음 (기기 저장)" : IsFake ? Describe(FakeCloud.Peek(PlayerKey, SampleSaveData.Slot)) : "실제 클라우드라 여기서 읽지 않음 (불러오기로 확인)");
            _builder.Append("\n게임 상태: 보석 ").Append(_gems).Append(" · 스테이지 ").Append(_stage);
            _info.text = _builder.ToString();

            var ready = service.IsSupported && service.State == ServiceState.Ready;
            _saveButton.interactable = ready && !_busy;
            _loadButton.interactable = ready && !_busy;
            _syncButton.interactable = ready && !_busy && service.IsCloud;
            _deleteButton.interactable = ready && !_busy;
            _reconnectButton.interactable = cloud != null && (cloud.Offline || cloud.Hang || cloud.FailWrite);
            _restartButton.interactable = !_busy;
        }

        private static string SafeRead(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception e)
            {
                return "(읽기 실패: " + e.Message + ")";
            }
        }

        private static string Describe(string text)
        {
            if (text == null) return "없음";
            var envelope = SaveEnvelope.Deserialize(text);
            if (envelope == null) return "<color=#ff8a80>깨짐 (읽을 수 없음)</color>";
            if (!envelope.IsIntact) return "<color=#ff8a80>깨짐 (체크섬 불일치)</color>";
            return $"rev {envelope.Revision} · 형식 {envelope.FormatVersion} · {envelope.DeviceId} · <size=18>{Shorten(envelope.Payload)}</size>";
        }

        private static string Shorten(string s) => s.Length <= 40 ? s : s.Substring(0, 37) + "...";

        private void EnsureSubscribed(ICloudSaveService service)
        {
            if (ReferenceEquals(service, _subscribed)) return;
            if (_subscribed != null) _subscribed.SlotChanged -= OnSlotChanged;
            _subscribed = service;
            _subscribed.SlotChanged += OnSlotChanged;
            _subscribed.ConflictHandler = AskConflictAsync;
        }

        private static void OnSlotChanged(string slot) => SampleLog.Info($"저장 슬롯 바뀜: {slot}");

        /// <summary>실제 게임은 두 저장의 시각과 내용을 보여 주고 고르게 한다. 테스트 창은 미리 고른 쪽을 쓴다.</summary>
        private Awaitable<ConflictChoice> AskConflictAsync(SaveConflict conflict)
        {
            SampleLog.Info($"저장 충돌: 이 기기 [{conflict.Local}] ↔ 클라우드 [{conflict.Cloud}] → {(_conflictChoice == ConflictChoice.KeepLocal ? "이 기기" : "클라우드")} 선택");
            return AwaitableUtil.Completed(_conflictChoice);
        }

        private void ToggleConflictChoice()
        {
            _conflictChoice = _conflictChoice == ConflictChoice.KeepLocal ? ConflictChoice.UseCloud : ConflictChoice.KeepLocal;
            UpdateConflictLabel();
        }

        private void UpdateConflictLabel()
        {
            var label = _conflictChoiceButton.GetComponentInChildren<Text>(true);
            if (label != null) label.text = _conflictChoice == ConflictChoice.KeepLocal ? "충돌 때: 이 기기" : "충돌 때: 클라우드";
        }

        // ------------------------------------------------------------ 버튼

        private async Awaitable SaveAsync()
        {
            _gems += 10;
            var payload = SampleSaveData.Write(_gems, _stage);
            _lastResult.text = "저장 중...";
            SampleLog.Info($"저장 요청: {payload}");
            var result = await PlatformCloudSave.Service.SaveAsync(SampleSaveData.Slot, payload);
            if (result.IsSuccess)
            {
                var value = result.Value;
                SampleLog.Info($"저장 성공: rev {value.Revision} · {(value.Uploaded ? "클라우드까지 올림" : "사본에만 (업로드 대기)")}");
                _lastResult.text = $"<color=#81c784>저장</color> rev {value.Revision}\n{(value.Uploaded ? "클라우드까지 올렸습니다." : "기기 사본에만 저장했습니다. 다음 동기화 때 올립니다.")}";
                return;
            }

            _gems -= 10;
            Fail("저장", result.Error);
        }

        private async Awaitable LoadAsync()
        {
            _lastResult.text = "불러오는 중...";
            var result = await PlatformCloudSave.Service.LoadAsync(SampleSaveData.Slot);
            if (!result.IsSuccess)
            {
                Fail("불러오기", result.Error);
                return;
            }

            var data = result.Value;
            if (data == null)
            {
                _gems = 0;
                _stage = 1;
                SampleLog.Info("불러오기: 저장 없음 (새 게임)");
                _lastResult.text = "저장이 없습니다. 새 게임으로 시작합니다.";
                return;
            }

            (_gems, _stage) = SampleSaveData.Read(data.Payload);
            SampleLog.Info($"불러오기 성공: {data.Payload} · rev {data.Revision} · {data.Source} · {data.DeviceId}{(data.MigratedSteps > 0 ? $" · 형식 {data.StoredFormatVersion}에서 변환 {data.MigratedSteps}단계" : string.Empty)}{(data.Offline ? " · 오프라인(사본)" : string.Empty)}");
            _lastResult.text =
                $"<color=#81c784>불러오기</color> {data.Payload}\nrev {data.Revision} · 출처 {(data.Source == SaveSource.Cloud ? "클라우드" : "기기 사본")} · 저장 기기 {data.DeviceId}\n" +
                $"저장 시각 {data.SavedAtUtc:yyyy-MM-dd HH:mm:ss}Z{(data.MigratedSteps > 0 ? $"\n형식 {data.StoredFormatVersion} → {SampleSaveData.FormatVersion} 변환" : string.Empty)}{(data.Offline ? "\n<color=#ffb74d>클라우드에 닿지 못해 사본을 씀</color>" : string.Empty)}";
        }

        private async Awaitable SyncAsync()
        {
            var uploaded = await PlatformCloudSave.Service.SyncAsync();
            SampleLog.Info($"동기화: {uploaded}건 올림 · 남은 대기 {PlatformCloudSave.Service.PendingUploadCount}");
            _lastResult.text = $"동기화: {uploaded}건 올렸습니다.";
        }

        private async Awaitable DeleteAsync()
        {
            var result = await PlatformCloudSave.Service.DeleteAsync(SampleSaveData.Slot);
            if (!result.IsSuccess)
            {
                Fail("삭제", result.Error);
                return;
            }

            _gems = 0;
            _stage = 1;
            SampleLog.Info("저장 삭제 (사본과 클라우드)");
            _lastResult.text = "저장을 지웠습니다.";
        }

        private void Fail(string what, ServiceError error)
        {
            SampleLog.Error($"{what} 실패: {error}");
            _lastResult.text = $"<color=#ff8a80>{error.Kind}</color>{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}\n{error.Message}";
        }

        private static void Reconnect()
        {
            FakeCloudSaveProvider.Latest?.ResetScenario();
            SampleLog.Info("가짜 클라우드 다시 연결. '동기화'로 대기 중인 저장을 올리세요.");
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
            SampleLog.Info("앱 재시작 흉내: 서비스를 다시 만들고 대기 중인 업로드를 다시 올림");
            await CloudSaveEdgeCaseScenarios.SimulateRestartAsync(() => EnsureSubscribed(PlatformCloudSave.Service));
            SampleLog.Info($"앱 재시작 흉내: 업로드 대기 {PlatformCloudSave.Service.PendingUploadCount}");
        }

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < CloudSaveEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = CloudSaveEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        // 시나리오는 가짜 클라우드를 직접 조작한다. 실제 제공사(steam-cloud 등)에는 걸리지 않는다.
        private static bool IsFake => PlatformCloudSave.Service.ActiveProviders.Contains(FakeCloudSaveProvider.Id);

        private static string NotFakeNote =>
            $"<color=#ffb74d>저장 제공사가 fake가 아니라({string.Join(", ", PlatformCloudSave.Service.ActiveProviders)}) 시나리오를 적용할 수 없습니다.</color> 버튼은 실제 제공사로 동작합니다.";

        private async Awaitable ApplyScenarioAsync(CloudSaveEdgeCaseScenario scenario)
        {
            if (!IsFake)
            {
                _scenarioInfo.text = NotFakeNote;
                return;
            }

            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            SampleLog.Info($"저장 시나리오 적용: [{scenario.Code}] {scenario.Title}");
            var note = await CloudSaveEdgeCaseScenarios.ApplyAsync(scenario, () => EnsureSubscribed(PlatformCloudSave.Service));
            EnsureSubscribed(PlatformCloudSave.Service);
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            SampleLog.Info($"저장 시나리오 적용 끝: {PlatformCloudSave.Service.State} · 업로드 대기 {PlatformCloudSave.Service.PendingUploadCount}");
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class CloudSaveTestWindow : UIWindow
    {
    }
}
#endif
