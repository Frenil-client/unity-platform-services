using System;
using System.Threading;
using AddressablesDelivery;
using AddressablesDelivery.Patching;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Auth;
using LobbyFlow.Content;
using LobbyFlow.Platform;
using LobbyFlow.Scenes;
using TMPro;
using UISystem;
using UnityEngine;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 첫 씬. 카탈로그 변경을 확인하고, 받을 것이 있으면 패치 팝업으로 받은 뒤 데이터를 읽고 로비로 간다(SPEC 6.2).
    /// 이 화면과 팝업은 앱에 내장된 리소스만 쓴다.
    /// </summary>
    public sealed class BootScreen : UIScreen
    {
        private const float CompletedHoldSeconds = 0.4f;

        [SerializeField] private TMP_Text _status;

        private long _downloadBytes;

        private enum BootStep
        {
            Download,
            Skip,
            Quit,
        }

        private async void Start()
        {
            try
            {
                await RunAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Boot 씬을 떠나면서 끊겼다. 다음 씬이 이어받는다.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _status.text = "시작하지 못했습니다.";
            }
        }

        private async Awaitable RunAsync(CancellationToken cancellationToken)
        {
            var patch = LobbyServices.PatchService;
            LobbyLog.Info($"Boot 시작, 패치 서비스 {patch.GetType().Name}, CCD 배지 {DescribeBadge()}");

            var check = await CheckWithRetryAsync(patch, cancellationToken);
            if (check == BootStep.Quit)
                return;

            if (check == BootStep.Download && !await DownloadAsync(patch, cancellationToken))
                return;

            if (!await LoadContentWithRetryAsync(cancellationToken))
                return;

            if (!await SignInWithRetryAsync(cancellationToken))
                return;

            _status.text = "로비로 이동합니다.";
            SceneFlow.Load(SceneFlow.Lobby);
        }

        private static string DescribeBadge() =>
            CcdLocation.PendingBadge == CcdLocation.Badge ? CcdLocation.Badge : $"{CcdLocation.Badge} → {CcdLocation.PendingBadge}";

        private async Awaitable<BootStep> CheckWithRetryAsync(IPatchService patch, CancellationToken cancellationToken)
        {
            while (true)
            {
                _status.text = "업데이트 확인 중…";
                try
                {
                    var result = await patch.CheckAsync(cancellationToken);
                    LobbyLog.Info($"Boot 카탈로그 확인 완료, 갱신 {result.CatalogUpdated}, 받을 크기 {ByteFormat.Format(result.DownloadBytes)}({result.DownloadBytes}바이트)");
                    _downloadBytes = result.DownloadBytes;
                    return result.HasUpdate ? BootStep.Download : BootStep.Skip;
                }
                catch (PatchNetworkException e)
                {
                    LobbyLog.Warning($"Boot 카탈로그 확인 실패: {e.Message}");

                    // 시작 패치를 이미 다 받아 두었으면 저장된 콘텐츠로 들어간다(SPEC 6.4).
                    if (await patch.HasCachedContentAsync(cancellationToken))
                    {
                        LobbyServices.PendingNotice = "서버에 연결할 수 없어 저장된 콘텐츠로 시작합니다.";
                        return BootStep.Skip;
                    }

                    _status.text = "서버에 연결할 수 없습니다.";
                    if (!await ErrorPopup.AskRetryAsync("서버에 연결할 수 없습니다.\n네트워크 연결을 확인해 주세요.", cancellationToken))
                    {
                        AppQuit.Quit();
                        return BootStep.Quit;
                    }
                }
            }
        }

        /// <summary>받기를 마쳤으면 true, 종료를 골랐으면 false.</summary>
        private async Awaitable<bool> DownloadAsync(IPatchService patch, CancellationToken cancellationToken)
        {
            var manager = UIManager.Instance;
            var popup = manager != null ? await manager.OpenAsync<PatchPopup>(cancellationToken) : null;
            if (popup == null)
            {
                LobbyLog.Error("패치 팝업을 열지 못했다");
                return false;
            }

            _status.text = "업데이트가 있습니다.";
            var onCellular = Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork;
            var message = $"추가 콘텐츠 {ByteFormat.Format(_downloadBytes)}를 받아야 합니다.";
            if (!await popup.AskDownloadAsync("업데이트", message, "종료", onCellular))
            {
                AppQuit.Quit();
                return false;
            }

            while (true)
            {
                try
                {
                    LobbyLog.Info("Boot 패치 다운로드 시작");
                    await patch.DownloadAsync(ContentAddresses.PatchBootLabel, popup.ShowProgress, cancellationToken);
                    break;
                }
                catch (PatchNetworkException e)
                {
                    LobbyLog.Warning($"Boot 패치 다운로드 실패: {e.Message}");
                    if (!await ErrorPopup.AskRetryAsync("다운로드가 중단됐습니다.\n다시 시도하면 받은 부분부터 이어서 받습니다.", cancellationToken))
                    {
                        AppQuit.Quit();
                        return false;
                    }
                }
            }

            LobbyLog.Info("Boot 패치 다운로드 완료");
            popup.ShowCompleted();
            await Awaitable.WaitForSecondsAsync(CompletedHoldSeconds, cancellationToken);
            return true;
        }

        /// <summary>
        /// 플랫폼 서비스를 초기화하고(자동 로그인) 로그인을 확인한다. 로그인했으면 true, 종료를 골랐으면 false.
        /// 서버에 닿지 않아도 지난 세션이 있으면 오프라인으로 들어간다(패치의 "저장된 콘텐츠로 시작"과 같은 정책).
        /// </summary>
        private async Awaitable<bool> SignInWithRetryAsync(CancellationToken cancellationToken)
        {
            // 수집 동의는 서비스 초기화 전에 묻는다. 답을 받기 전에 나간 이벤트(자동 로그인 등)는 기록하지 않는다.
            await GamePlatform.AskAnalyticsConsentAsync(() => ErrorPopup.AskRetryAsync(
                "게임 개선을 위해 플레이 기록(로그인, 광고 보상, 구매, 챕터 입장과 클리어, 업적)을 수집해도 될까요?\n로비의 설정에서 언제든 바꿀 수 있습니다.",
                cancellationToken, "거절", "동의", "수집 동의"));
            cancellationToken.ThrowIfCancellationRequested();

            _status.text = "로그인 중…";
            await GamePlatform.InitializeAsync();
            cancellationToken.ThrowIfCancellationRequested();

            var auth = PlatformAuth.Service;
            if (!auth.IsSupported)
            {
                LobbyLog.Warning("계정 제공사가 없어 로그인 없이 시작한다");
                return true;
            }

            // 지난번에 로그인해 둔 계정이 없거나(처음, 로그아웃) 자동 로그인이 안 됐으면 로그인 화면을 보여 준다.
            var error = auth.LastSignInError;
            while (auth.CurrentUser == null)
            {
                if (error != null) LobbyLog.Warning($"로그인 안 됨: {error}");
                var notice = error?.SdkCode == "BANNED"
                    ? "이용이 제한된 계정입니다. 다른 계정으로 로그인해 주세요."
                    : error?.Kind == ErrorKind.Network
                        ? "로그인 서버에 연결할 수 없습니다. 네트워크 연결을 확인한 뒤 다시 골라 주세요."
                        : null;

                _status.text = "로그인 방법을 고르세요.";
                var choice = await TitlePopup.ChooseAsync(notice, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (choice == null)
                {
                    AppQuit.Quit();
                    return false;
                }

                _status.text = "로그인 중…";
                var result = await GamePlatform.SignInAsync(choice.Length == 0 ? null : choice);
                cancellationToken.ThrowIfCancellationRequested();
                error = result.IsSuccess ? null : result.Error;
                if (error?.Kind == ErrorKind.Cancelled) error = null;
            }

            var user = auth.CurrentUser;
            LobbyLog.Info($"로그인: {user}");
            if (user.IsOffline)
            {
                var notice = "로그인 서버에 연결할 수 없어 오프라인으로 시작합니다. 광고 보상과 구매는 연결된 뒤 이용할 수 있습니다.";
                LobbyServices.PendingNotice = string.IsNullOrEmpty(LobbyServices.PendingNotice) ? notice : LobbyServices.PendingNotice + "\n" + notice;
            }

            return true;
        }

        /// <summary>데이터를 읽었으면 true, 종료를 골랐으면 false.</summary>
        private async Awaitable<bool> LoadContentWithRetryAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                _status.text = "데이터 읽는 중…";
                try
                {
                    await LobbyServices.ReloadContentAsync();
                    return true;
                }
                catch (ContentDataException e)
                {
                    LobbyLog.Error($"데이터 오류: {e.Message}");
                    if (!await ErrorPopup.AskRetryAsync($"게임 데이터를 읽지 못했습니다.\n{e.Message}", cancellationToken))
                    {
                        AppQuit.Quit();
                        return false;
                    }
                }
            }
        }
    }
}
