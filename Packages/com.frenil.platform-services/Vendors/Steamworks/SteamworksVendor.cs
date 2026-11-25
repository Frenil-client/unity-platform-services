using System;
using Steamworks;
using UnityEngine;

namespace Frenil.PlatformServices.Vendors.Steamworks
{
    /// <summary>
    /// 여러 카테고리(계정, 업적, 저장)가 함께 쓰는 Steamworks 초기화 (SPEC 4.5 Vendors).
    /// 처음 부른 제공사가 초기화하고, 다음부터는 같은 결과를 돌려준다. 실패했으면 다음 호출이 다시 시도한다.
    /// 초기화되면 매 프레임 SteamAPI.RunCallbacks를 돌리고, 오버레이가 열린 동안 AppLifecycle을 멈춘다(시간 제한에서 뺀다).
    /// </summary>
    public static class SteamworksVendor
    {
        /// <summary>Valve 공개 테스트 앱 Spacewar. 자기 앱이 없을 때 쓴다(SPEC 1.1).</summary>
        public static readonly uint TestAppId = 480;

        /// <summary>오버레이가 열린 동안의 AppLifecycle 멈춤 이유.</summary>
        public const string OverlayPauseReason = "steam-overlay";

        private static Callback<GameOverlayActivated_t> s_overlayCallback;
        private static GameObject s_pump;

        public static bool IsInitialized { get; private set; }

        /// <summary>초기화한 앱 ID. 초기화 전이면 0.</summary>
        public static uint AppId { get; private set; }

        public static bool IsOverlayActive { get; private set; }

        /// <summary>오버레이가 열리고(true) 닫힐 때(false) 알린다. 메인 스레드에서 부른다.</summary>
        public static event Action<bool> OverlayChanged;

        /// <summary>
        /// Steamworks를 초기화한다. 이미 했으면 앱 ID가 같은지만 본다.
        /// Steam 클라이언트가 꺼져 있으면 Network(STEAM_NOT_RUNNING), 그 밖의 실패는 Sdk.
        /// </summary>
        public static Result Initialize(uint appId, string providerId = null)
        {
            if (appId == 0) appId = TestAppId;

            if (IsInitialized)
            {
                return appId == AppId
                    ? Result.Success
                    : Result.Fail(ErrorKind.Sdk,$"Steamworks is already initialized with app {AppId}, not {appId}.", providerId, "STEAM_APP_MISMATCH");
            }

            if (!Packsize.Test())
            {
                return Result.Fail(ErrorKind.Sdk, "Steamworks.NET Packsize test failed (wrong platform build).", providerId, "STEAM_PACKSIZE");
            }

            if (!DllCheck.Test())
            {
                return Result.Fail(ErrorKind.Sdk, "steam_api64.dll version does not match Steamworks.NET.", providerId, "STEAM_DLL");
            }

            // steam_appid.txt 대신 환경 변수로 앱 ID를 알린다. Steam 클라이언트로 실행하지 않은 에디터와 개발 빌드도 같은 방법이다.
            Environment.SetEnvironmentVariable("SteamAppId", appId.ToString());
            Environment.SetEnvironmentVariable("SteamGameId", appId.ToString());

            ESteamAPIInitResult init;
            string message;
            try
            {
                init = SteamAPI.InitEx(out message);
            }
            catch (DllNotFoundException e)
            {
                return Result.Fail(ErrorKind.Sdk, $"steam_api64.dll not found: {e.Message}", providerId, "STEAM_DLL");
            }

            if (init != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
            {
                var kind = init == ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient ? ErrorKind.Network : ErrorKind.Sdk;
                var code = init == ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient ? "STEAM_NOT_RUNNING" : "STEAM_INIT";
                return Result.Fail(kind, $"SteamAPI.InitEx failed ({init}): {message}", providerId, code);
            }

            IsInitialized = true;
            AppId = appId;
            s_overlayCallback = Callback<GameOverlayActivated_t>.Create(OnOverlay);
            InstallPump();
            Debug.Log($"[PlatformServices] Steamworks initialized (app {appId}, user {SteamUser.GetSteamID()}).");
            return Result.Success;
        }

        private static void OnOverlay(GameOverlayActivated_t data)
        {
            var active = data.m_bActive != 0;
            if (active == IsOverlayActive) return;
            IsOverlayActive = active;
            AppLifecycle.SetPaused(OverlayPauseReason, active);
            Debug.Log($"[PlatformServices] Steam overlay {(active ? "opened" : "closed")} (paused {AppLifecycle.IsPaused}, active time {AppLifecycle.ActiveSeconds:0.0}s).");
            OverlayChanged?.Invoke(active);
        }

        /// <summary>테스트와 진단용: 실제 오버레이 없이 오버레이 열림·닫힘을 흉내 낸다.</summary>
        public static void SimulateOverlay(bool active)
        {
            var data = new GameOverlayActivated_t { m_bActive = (byte)(active ? 1 : 0), m_bUserInitiated = true };
            OnOverlay(data);
        }

        private static void InstallPump()
        {
            if (s_pump != null) return;
            s_pump = new GameObject("PlatformServices.Steamworks") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(s_pump);
            s_pump.AddComponent<SteamworksPump>();
        }

        private static void Shutdown()
        {
            if (!IsInitialized) return;
            if (IsOverlayActive) AppLifecycle.SetPaused(OverlayPauseReason, false);
            s_overlayCallback?.Dispose();
            s_overlayCallback = null;
            SteamAPI.Shutdown();
            IsInitialized = false;
            IsOverlayActive = false;
            AppId = 0;
        }

        // 도메인 리로드를 끈 에디터: 이전 플레이의 초기화를 지우고 시작한다(SteamAPI는 플레이를 끝낼 때 내렸다).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Shutdown();
            s_pump = null;
            OverlayChanged = null;
        }

        private sealed class SteamworksPump : MonoBehaviour
        {
            private void Update()
            {
                if (IsInitialized) SteamAPI.RunCallbacks();
            }

            // 에디터 플레이 종료와 앱 종료 모두 여기로 온다. 에디터에서 내리지 않으면 다음 플레이의 초기화가 꼬인다.
            private void OnDestroy() => Shutdown();
        }
    }
}
