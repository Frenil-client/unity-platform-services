// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_AUTH
using System;
using System.Linq;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Auth.Fake;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace PlatformServicesSample
{
    /// <summary>
    /// 계정 카테고리 테스트 창. 로그인, 로그아웃, 앱 재시작 흉내로 SPEC 6.1 흐름을 확인한다.
    /// 가운데 시나리오 목록에서 계정 엣지케이스를 골라 적용한다 (가짜 SDK와 가짜 서버).
    /// 로그인은 창이 오래 떠 있을 수 있어 창 전체를 막지 않는다. 로그인 중에도 로그아웃을 누를 수 있다.
    /// </summary>
    public sealed class AuthTestWindow : UIWindow
    {
        [Header("기본")]
        [SerializeField] private Text _info;
        [SerializeField] private Text _lastResult;
        [SerializeField] private Button _signInButton;
        [SerializeField] private Button _silentSignInButton;
        [SerializeField] private Button _signInTwiceButton;
        [SerializeField] private Button _signOutButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _reconnectButton;
        [SerializeField] private Button _closeButton;

        [Header("엣지케이스")]
        [SerializeField] private Text _scenarioInfo;
        [SerializeField] private RectTransform _scenarioList;
        [SerializeField] private Button _scenarioTemplate;

        private readonly StringBuilder _builder = new StringBuilder();
        private IAuthService _subscribed;
        private bool _busy;
        private float _nextRefresh;

        private void Awake()
        {
            _signInButton.onClick.AddListener(() => _ = SignInAsync(true));
            _silentSignInButton.onClick.AddListener(() => _ = SignInAsync(false));
            _signInTwiceButton.onClick.AddListener(() => _ = SignInTwiceAsync());
            _signOutButton.onClick.AddListener(() => _ = SignOutAsync());
            _restartButton.onClick.AddListener(() => _ = RunAsync(RestartAsync));
            _reconnectButton.onClick.AddListener(Reconnect);
            _closeButton.onClick.AddListener(Close);
            BuildScenarioButtons();
        }

        protected override void OnOpened()
        {
            _lastResult.text = "아직 실행하지 않았습니다.";
            _scenarioInfo.text = IsFake ? "아래 목록에서 시나리오를 고르면 상황이 적용됩니다.\n적용은 앱 재시작과 같아서 자동 로그인 결과가 바로 나옵니다." : NotFakeNote;
            Refresh();
        }

        private void OnDestroy()
        {
            if (_subscribed != null) _subscribed.UserChanged -= OnUserChanged;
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
            var service = PlatformAuth.Service;
            EnsureSubscribed(service);

            var server = SampleBackend.Auth;
            var user = service.CurrentUser;
            var saved = AuthSession.Deserialize(SafeLoad());

            _builder.Clear();
            _builder.Append("지원: ").Append(service.IsSupported ? "예" : "<color=#ffb74d>아니오</color>")
                .Append("    상태: ").Append(service.State)
                .Append("    제공사: ").Append(service.ActiveProviders.Count == 0 ? "없음" : string.Join(", ", service.ActiveProviders));
            _builder.Append("\n로그인: ").Append(StateText(service.AuthState));
            if (user != null)
            {
                _builder.Append("  ").Append(user.IsAnonymous ? "익명" : "계정").Append(" · ").Append(user.DisplayName);
                if (user.IsOffline) _builder.Append("  <color=#ffb74d>오프라인 이어 쓰기</color>");
            }

            _builder.Append("\n게임 사용자 ID: ").Append(PlatformServices.Player.PlayerId ?? "<color=#ffb74d>없음</color>");
            // 가짜 SDK는 로그인 전에도 계정을 들고 있다. 실제 SDK는 로그인 결과의 제공사 사용자를 보여 준다.
            _builder.Append("\nSDK 사용자: ").Append((IsFake ? FakeAuthAccount.CurrentUserId : service.CurrentUser?.ProviderUserId) ?? "없음")
                .Append("    저장 세션: ").Append(saved == null ? "없음" : saved.PlayerId);
            _builder.Append("\n서버 사용자 ").Append(server.PlayerCount).Append("명 · 검증 요청 ").Append(server.VerifyRequestCount)
                .Append("회").Append(server.Offline ? "    <color=#ffb74d>서버 오프라인</color>" : string.Empty);
            _info.text = _builder.ToString();

            var supported = service.IsSupported && service.State == ServiceState.Ready;
            var signingIn = service.AuthState == AuthState.SigningIn;
            _signInButton.interactable = supported && !signingIn;
            _silentSignInButton.interactable = supported && !signingIn;
            _signInTwiceButton.interactable = supported && !signingIn;
            // 자동 로그인 중(초기화 중)에도 로그아웃으로 취소할 수 있다.
            _signOutButton.interactable = service.IsSupported;
            _restartButton.interactable = !_busy;
            _reconnectButton.interactable = server.Offline;
        }

        private static string StateText(AuthState state)
        {
            switch (state)
            {
                case AuthState.SignedIn: return "<color=#81c784>로그인됨</color>";
                case AuthState.SigningIn: return "<color=#ffb74d>로그인 중</color>";
                default: return "로그아웃";
            }
        }

        private static string SafeLoad()
        {
            try
            {
                return SampleBackend.AuthSessions.Load();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>서비스는 시나리오 적용과 재시작 때 새로 만들어진다. 사용자 변경 알림을 새 서비스에 다시 건다.</summary>
        private void EnsureSubscribed(IAuthService service)
        {
            if (ReferenceEquals(service, _subscribed)) return;
            if (_subscribed != null) _subscribed.UserChanged -= OnUserChanged;
            _subscribed = service;
            _subscribed.UserChanged += OnUserChanged;
        }

        private static void OnUserChanged(AuthUser user)
        {
            SampleLog.Info(user == null ? "사용자 변경: 로그아웃" : $"사용자 변경: {user}{(user.IsNewPlayer ? " · 새 사용자" : string.Empty)}");
        }

        // ------------------------------------------------------------ 로그인

        private async Awaitable SignInAsync(bool interactive)
        {
            try
            {
                var label = interactive ? "로그인 (창)" : "창 없이 로그인";
                _lastResult.text = label + " 중...";
                SampleLog.Info(label + " 요청");
                var result = await PlatformAuth.Service.SignInAsync(interactive);
                Show(result);
                if (result.IsSuccess) await ShowProviderTokenAsync();
            }
            catch (Exception e)
            {
                SampleLog.Error("로그인 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        private async Awaitable SignInTwiceAsync()
        {
            try
            {
                var service = PlatformAuth.Service;
                var first = service.SignInAsync();
                if (first.GetAwaiter().IsCompleted)
                {
                    SampleLog.Info(IsFake
                        ? "첫 로그인이 바로 끝나 동시 요청이 아닙니다. '로그아웃' 뒤 '로그인 연타' 시나리오를 먼저 적용하세요."
                        : "첫 로그인이 바로 끝나 동시 요청이 아닙니다(이미 로그인됨). '로그아웃' 뒤 다시 누르세요.");
                    Show(await first);
                    return;
                }

                var second = await service.SignInAsync();
                if (second.IsSuccess) SampleLog.Error("두 번째 로그인이 성공해 로그인이 겹쳤습니다.");
                else SampleLog.Info("두 번째 로그인 요청 거절: " + second.Error);
                Show(await first);
            }
            catch (Exception e)
            {
                SampleLog.Error("로그인 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        /// <summary>게임 서버에 넘길 제공사 토큰(Steam 티켓, Firebase ID 토큰 등)을 받아 길이만 보인다. 값은 비밀이라 로그에 남기지 않는다.</summary>
        private async Awaitable ShowProviderTokenAsync()
        {
            var token = await PlatformAuth.Service.GetProviderTokenAsync();
            var line = token.IsSuccess ? $"제공사 토큰: {token.Value?.Length ?? 0}자" : $"제공사 토큰 실패: {token.Error}";
            SampleLog.Info(line);
            _lastResult.text += "\n" + line;
        }

        private void Show(Result<AuthUser> result)
        {
            if (result.IsSuccess)
            {
                var user = result.Value;
                SampleLog.Info($"로그인 성공: {user}{(user.IsNewPlayer ? " · 새 사용자" : string.Empty)}");
                _lastResult.text =
                    $"<color=#81c784>로그인</color> {user.PlayerId}\n제공사 사용자: {user.ProviderUserId}\n새 사용자: {(user.IsNewPlayer ? "예" : "아니오")}    익명: {(user.IsAnonymous ? "예" : "아니오")}\n오프라인 이어 쓰기: {(user.IsOffline ? "<color=#ffb74d>예</color> (서버 확인 전)" : "아니오")}";
                return;
            }

            var error = result.Error;
            if (error.Kind == ErrorKind.Cancelled)
            {
                SampleLog.Info($"로그인 취소: {error.Message} (안내 없음)");
                _lastResult.text = "로그인을 취소했습니다. 안내하지 않습니다.\n" + error.Message;
                return;
            }

            SampleLog.Error("로그인 실패: " + error);
            _lastResult.text = $"<color=#ff8a80>{error.Kind}</color>{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}\n{error.Message}";
        }

        private async Awaitable SignOutAsync()
        {
            try
            {
                var result = await PlatformAuth.Service.SignOutAsync();
                SampleLog.Info(result.IsSuccess ? "로그아웃 (다음 실행에서 자동 로그인 안 함)" : "로그아웃 (SDK 오류, 게임 쪽은 로그아웃됨): " + result.Error);
                _lastResult.text = "로그아웃했습니다. 사용자 ID가 비었습니다.";
            }
            catch (Exception e)
            {
                SampleLog.Error("로그아웃 예외: " + e.Message);
                Debug.LogException(e);
            }
        }

        private void Reconnect()
        {
            SampleBackend.Auth.Offline = false;
            SampleLog.Info("가짜 서버 다시 연결. '창 없이 로그인'으로 서버 확인을 다시 하세요.");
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
            SampleLog.Info("앱 재시작 흉내: 계정 서비스를 다시 만들고 자동 로그인");
            await AuthEdgeCaseScenarios.SimulateRestartAsync();
            ReportAutoSignIn("앱 재시작 흉내");
        }

        private void BuildScenarioButtons()
        {
            _scenarioTemplate.gameObject.SetActive(false);
            for (var i = 0; i < AuthEdgeCaseScenarios.All.Count; i++)
            {
                var scenario = AuthEdgeCaseScenarios.All[i];
                var button = Instantiate(_scenarioTemplate, _scenarioList);
                button.name = $"Scenario_{i:00}";
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<Text>(true);
                if (label != null) label.text = $"<color=#9ecbff>[{scenario.Code}]</color> {scenario.Title}";
                button.onClick.AddListener(() => _ = RunAsync(() => ApplyScenarioAsync(scenario)));
            }
        }

        // 시나리오는 가짜 SDK와 가짜 서버를 직접 조작한다. 실제 제공사(steam 등)에는 걸리지 않는다.
        private static bool IsFake => PlatformAuth.Service.ActiveProviders.Contains(FakeAuthProvider.Id);

        private static string NotFakeNote =>
            $"<color=#ffb74d>계정 제공사가 fake가 아니라({string.Join(", ", PlatformAuth.Service.ActiveProviders)}) 시나리오를 적용할 수 없습니다.</color> 버튼은 실제 제공사로 동작합니다.";

        private async Awaitable ApplyScenarioAsync(AuthEdgeCaseScenario scenario)
        {
            if (!IsFake)
            {
                _scenarioInfo.text = NotFakeNote;
                return;
            }

            _scenarioInfo.text = $"<b>{scenario.Title}</b>\n적용 중...";
            SampleLog.Info($"계정 시나리오 적용: [{scenario.Code}] {scenario.Title}");
            var note = await AuthEdgeCaseScenarios.ApplyAsync(scenario);
            EnsureSubscribed(PlatformAuth.Service);
            _scenarioInfo.text =
                $"<b>[{scenario.Code}] {scenario.Title}</b>\n\n<color=#9ecbff>순서</color>  {scenario.Steps}\n\n<color=#9ecbff>기대 결과</color>  {scenario.Expected}" +
                (string.IsNullOrEmpty(note) ? string.Empty : "\n\n" + note);
            ReportAutoSignIn("시나리오 적용");
        }

        /// <summary>재시작(서비스 재생성)의 자동 로그인 결과를 기록한다.</summary>
        private void ReportAutoSignIn(string what)
        {
            var service = PlatformAuth.Service;
            var user = service.CurrentUser;
            if (user == null)
            {
                var error = service.LastSignInError;
                var reason = error == null ? "자동 로그인 안 함(직접 로그아웃했거나 꺼짐)" : $"{error.Kind}{(error.SdkCode == null ? string.Empty : $" ({error.SdkCode})")}: {error.Message}";
                if (error != null && error.Kind != ErrorKind.NotReady) SampleLog.Error($"{what}: 자동 로그인 실패 · {reason}");
                else SampleLog.Info($"{what}: 로그아웃 상태 · {reason}");
                _lastResult.text = $"{what}: 로그아웃 상태, 사용자 ID 없음\n{reason}";
                return;
            }

            SampleLog.Info($"{what}: 자동 로그인 {user}{(user.IsNewPlayer ? " · 새 사용자" : string.Empty)}");
            _lastResult.text = $"{what}: 자동 로그인 <color=#81c784>{user.PlayerId}</color>{(user.IsOffline ? "  <color=#ffb74d>오프라인 이어 쓰기</color>" : string.Empty)}\n새 사용자: {(user.IsNewPlayer ? "예" : "아니오")}";
        }
    }
}
#else
using UISystem;

namespace PlatformServicesSample
{
    /// <summary>카테고리 패키지가 없을 때 남기는 빈 창. 창 프리팹이 스크립트를 잃지 않게 이름만 둔다. 테스트 화면은 이 창을 열지 않는다.</summary>
    public sealed class AuthTestWindow : UIWindow
    {
    }
}
#endif
