using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.CloudSave;
using LobbyFlow.Platform;
using TMPro;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 설정. 수집 동의를 바꾸고, 저장 상태를 보고 지금 동기화한다.
    /// 개발 빌드에서는 개발자 메뉴로 실패 상황(서버 끊김, 지급 응답 없음, 다른 기기 저장, 저장 충돌)을 만들고 분석 기록을 본다.
    /// </summary>
    public sealed class SettingsPopup : UIPopup
    {
        [SerializeField] private TMP_Text _consent;
        [SerializeField] private Button _consentButton;
        [SerializeField] private TMP_Text _save;
        [SerializeField] private Button _syncButton;
        [SerializeField] private GameObject _devGroup;
        [SerializeField] private Button _offlineButton;
        [SerializeField] private Button _dropButton;
        [SerializeField] private Button _otherDeviceButton;
        [SerializeField] private Button _conflictButton;
        [SerializeField] private TMP_Text _events;
        [SerializeField] private Button _closeButton;

        private bool _busy;
        private float _nextRefresh;

        private void Awake()
        {
            _consentButton.onClick.AddListener(ToggleConsent);
            _syncButton.onClick.AddListener(() => Run(async () => MessageToast.Show(await GameProgress.SyncAsync())));
            _offlineButton.onClick.AddListener(ToggleOffline);
            _dropButton.onClick.AddListener(DropGrants);
            _otherDeviceButton.onClick.AddListener(() => Run(async () => MessageToast.Show(await GameProgress.SimulateOtherDeviceAsync(false))));
            _conflictButton.onClick.AddListener(() => Run(async () => MessageToast.Show(await GameProgress.SimulateOtherDeviceAsync(true))));
            _closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpened()
        {
            _devGroup.SetActive(Debug.isDebugBuild);
            Refresh();
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            var analytics = PlatformAnalytics.Service;
            var consent = analytics.IsSupported ? analytics.Consent : ConsentState.Unknown;
            _consent.text = !analytics.IsSupported
                ? "분석 수집: 이 플랫폼에 분석 제공사가 없습니다."
                : consent == ConsentState.Granted
                    ? "분석 수집: <color=#81c784>동의함</color>  <size=80%><color=#aab>로그인, 광고 보상, 구매, 업적, 챕터 기록을 보냅니다.</color></size>"
                    : "분석 수집: <color=#ffb74d>거절함</color>  <size=80%><color=#aab>아무 기록도 보내지 않습니다.</color></size>";
            _consentButton.GetComponentInChildren<TMP_Text>(true).text = consent == ConsentState.Granted ? "동의 철회" : "동의하기";
            _consentButton.interactable = analytics.IsSupported;

            var save = PlatformCloudSave.Service;
            _save.text = !save.IsSupported
                ? "진행 저장: 이 플랫폼에 저장 제공사가 없습니다."
                : $"진행 저장 ({(save.IsCloud ? "클라우드" : "기기에만")})\n{GameProgress.LastSaveStatus}" +
                  (save.PendingUploadCount > 0 ? $"\n<color=#ffb74d>업로드 대기 {save.PendingUploadCount}건</color>" : string.Empty);
            _syncButton.interactable = !_busy && save.IsSupported;

            if (!_devGroup.activeSelf) return;
            var server = GamePlatform.Server;
            _offlineButton.GetComponentInChildren<TMP_Text>(true).text = server != null && server.Offline ? "서버 다시 연결" : "서버 연결 끊기";
            _dropButton.GetComponentInChildren<TMP_Text>(true).text = server != null && server.DropGrantRequests > 0
                ? $"지급 응답 없음 ({server.DropGrantRequests}번 남음)"
                : "다음 지급 응답 없음(확인 중 만들기)";
            _otherDeviceButton.interactable = !_busy;
            _conflictButton.interactable = !_busy;
            _events.text = GamePlatform.RecentEvents.Count == 0
                ? "분석 기록: 아직 없음"
                : "분석 기록 (최근)\n" + string.Join("\n", GamePlatform.RecentEvents);
        }

        private void ToggleConsent()
        {
            var granted = PlatformAnalytics.Service.Consent != ConsentState.Granted;
            GamePlatform.SetAnalyticsConsent(granted);
            MessageToast.Show(granted ? "분석 수집에 동의했습니다." : "분석 수집 동의를 철회했습니다. 이후 기록을 보내지 않습니다.");
            Refresh();
        }

        private void ToggleOffline()
        {
            var server = GamePlatform.Server;
            if (server == null) return;
            server.Offline = !server.Offline;
            MessageToast.Show(server.Offline
                ? "서버 연결을 끊었습니다. 광고 보상, 구매, 클리어 보상이 실패합니다."
                : "서버에 다시 연결했습니다. '지금 동기화'나 다음 접속 때 밀린 것을 보냅니다.");
            Refresh();
        }

        private void DropGrants()
        {
            var server = GamePlatform.Server;
            if (server == null) return;
            // 클라이언트 자동 재시도(3회)를 모두 놓치면 "확인 중"이 된다. 다음 접속(또는 다시 시도) 때 지급된다.
            server.DropGrantRequests = 3;
            MessageToast.Show("다음 광고 보상이나 구매는 서버 응답을 받지 못해 '확인 중'이 됩니다.");
            Refresh();
        }

        private async void Run(Func<Awaitable> action)
        {
            if (_busy) return;
            _busy = true;
            try
            {
                await action();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
