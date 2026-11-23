using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Auth.Fake;
using Frenil.PlatformServices.Testing.Auth;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Tests
{
    /// <summary>
    /// 로그인 흐름 엣지케이스 (SPEC 6.1). 가짜 SDK와 가짜 서버, 직접 움직이는 시계, 즉시 지연으로 재현한다.
    /// "앱 재시작"은 같은 디스크 저장소와 같은 가짜 SDK 상태를 두고 서비스만 새로 만들어 재현한다.
    /// </summary>
    public sealed class AuthFlowTests
    {
        private DateTime _now;
        private FakeAuthBackend _server;
        private MemoryAuthSessionStore _disk;
        private string _playerId;
        private bool _autoSignIn;

        [SetUp]
        public void SetUp()
        {
            FakeAuthAccount.Reset();
            _now = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc);
            _server = new FakeAuthBackend { Delay = AwaitableUtil.ImmediateDelay };
            _disk = new MemoryAuthSessionStore();
            _playerId = null;
            _autoSignIn = true;
        }

        [TearDown]
        public void TearDown() => FakeAuthAccount.Reset();

        private (IAuthService service, FakeAuthProvider sdk) Launch(Action<FakeAuthProvider> configure = null, bool noBackend = false)
        {
            // 새 프로세스: PlatformServices.Player는 비어 있다.
            _playerId = null;
            var sdk = new FakeAuthProvider(new ProviderContext(AuthCategory.Id, "fake", null, new PlayerContext()))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
            configure?.Invoke(sdk);
            var deps = new AuthDependencies
            {
                Backend = () => noBackend ? null : _server,
                Store = () => _disk,
                AutoSignIn = () => _autoSignIn,
                SetPlayerId = id => _playerId = id,
                UtcNow = () => _now,
                Delay = AwaitableUtil.ImmediateDelay,
            };
            var service = new AuthService(sdk, deps);
            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);
            return (service, sdk);
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        // ---------------------------------------------------------------- 자동 로그인과 재시작

        [Test]
        public void Init_AutoSignsInAnonymously_AndSetsPlayerId()
        {
            var (service, _) = Launch();

            Assert.AreEqual(AuthState.SignedIn, service.AuthState);
            Assert.IsTrue(service.CurrentUser.IsAnonymous);
            Assert.IsTrue(service.CurrentUser.IsNewPlayer);
            Assert.IsFalse(service.CurrentUser.IsOffline);
            Assert.AreEqual(service.CurrentUser.PlayerId, _playerId);
            Assert.IsNotNull(AuthSession.Deserialize(_disk.Data), "서버 확인 뒤 세션을 저장한다");
        }

        [Test]
        public void Restart_SameAccount_SamePlayer_NotNew()
        {
            var (first, _) = Launch();
            var playerId = first.CurrentUser.PlayerId;

            var (second, _) = Launch();

            Assert.AreEqual(playerId, second.CurrentUser.PlayerId);
            Assert.IsFalse(second.CurrentUser.IsNewPlayer);
            Assert.AreEqual(1, _server.PlayerCount);
        }

        [Test]
        public void AutoSignInOff_StaysSignedOut()
        {
            _autoSignIn = false;
            var (service, _) = Launch();

            Assert.AreEqual(AuthState.SignedOut, service.AuthState);
            Assert.IsNull(_playerId);
            Assert.AreEqual(0, _server.VerifyRequestCount);
        }

        [Test]
        public void NoBackend_InitSucceeds_SignInNotSupported()
        {
            var (service, _) = Launch(noBackend: true);

            Assert.AreEqual(ServiceState.Ready, service.State);
            Assert.AreEqual(ErrorKind.NotSupported, Run(service.SignInAsync()).Error.Kind);
        }

        [Test]
        public void InteractionRequired_AutoSignInSkipped_ThenInteractiveSignIn()
        {
            var (service, _) = Launch(sdk => sdk.RequireInteraction = true);
            Assert.AreEqual(AuthState.SignedOut, service.AuthState, "창이 필요하면 자동 로그인을 건너뛴다");
            Assert.AreEqual(0, FakeAuthAccount.InteractiveCount, "자동 로그인은 창을 띄우지 않는다");

            var result = Run(service.SignInAsync());

            Assert.IsTrue(result.IsSuccess);
            Assert.IsFalse(result.Value.IsAnonymous);
            Assert.AreEqual(1, FakeAuthAccount.InteractiveCount);
            Assert.AreEqual(result.Value.PlayerId, _playerId);
        }

        [Test]
        public void SignIn_WhenAlreadySignedIn_ReturnsCurrentUser_WithoutServer()
        {
            var (service, _) = Launch();
            var before = _server.VerifyRequestCount;

            var result = Run(service.SignInAsync());

            Assert.AreSame(service.CurrentUser, result.Value);
            Assert.AreEqual(before, _server.VerifyRequestCount);
        }

        // ---------------------------------------------------------------- SDK 단계 실패

        [Test]
        public void Cancel_IsCancelled_NoServerCall()
        {
            var (service, _) = Launch(sdk =>
            {
                sdk.RequireInteraction = true;
                sdk.CancelSignIn = true;
            });

            var result = Run(service.SignInAsync());

            Assert.AreEqual(ErrorKind.Cancelled, result.Error.Kind);
            Assert.AreEqual(AuthState.SignedOut, service.AuthState);
            Assert.AreEqual(0, _server.VerifyRequestCount);
            Assert.IsNull(_playerId);
        }

        [Test]
        public void SdkFailure_IsSdk_WithProviderId()
        {
            _autoSignIn = false;
            var (service, sdk) = Launch(s => s.FailSignIn = true);

            var result = Run(service.SignInAsync());

            Assert.AreEqual(ErrorKind.Sdk, result.Error.Kind);
            Assert.AreEqual("fake", result.Error.ProviderId);
            Assert.AreEqual("FAKE_SIGN_IN", result.Error.SdkCode);
        }

        [Test]
        public void InitializeFailure_FailsService()
        {
            var sdk = new FakeAuthProvider(new ProviderContext(AuthCategory.Id, "fake", null, new PlayerContext())) { FailInitialize = true };
            var service = new AuthService(sdk, new AuthDependencies { Backend = () => _server, Store = () => _disk, SetPlayerId = _ => { } });

            Assert.AreEqual(ErrorKind.Sdk, Run(service.InitializeAsync()).Error.Kind);
            Assert.AreEqual(ServiceState.Failed, service.State);
        }

        // ---------------------------------------------------------------- 서버 검증

        [Test]
        public void ServerRejectsToken_Backend_NoPlayerId_SessionCleared()
        {
            _autoSignIn = false;
            _server.RejectTokens = true;
            var (service, _) = Launch();

            var result = Run(service.SignInAsync(false));

            Assert.AreEqual(ErrorKind.Backend, result.Error.Kind);
            Assert.AreEqual("INVALID_TOKEN", result.Error.SdkCode);
            Assert.IsNull(_playerId);
            Assert.IsNull(AuthSession.Deserialize(_disk.Data));
        }

        [Test]
        public void TokenExpired_RefreshesOnce_ThenSucceeds()
        {
            _autoSignIn = false;
            var (service, _) = Launch(sdk => sdk.ExpiredTokenCount = 1);

            var result = Run(service.SignInAsync(false));

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.AreEqual(2, _server.VerifyRequestCount, "만료 → 새 토큰으로 한 번 더");
        }

        [Test]
        public void TokenExpiredTwice_GivesUp_AfterOneRefresh()
        {
            _autoSignIn = false;
            var (service, _) = Launch(sdk => sdk.ExpiredTokenCount = 2);

            var result = Run(service.SignInAsync(false));

            Assert.AreEqual("TOKEN_EXPIRED", result.Error.SdkCode);
            Assert.AreEqual(2, _server.VerifyRequestCount, "새로 고침은 한 번만");
        }

        [Test]
        public void NetworkOnce_RetriesAndSucceeds()
        {
            _server.FailBeforeProcessCount = 1;
            var (service, _) = Launch();

            Assert.AreEqual(AuthState.SignedIn, service.AuthState);
            Assert.IsFalse(service.CurrentUser.IsOffline);
            Assert.AreEqual(2, _server.VerifyRequestCount);
        }

        [Test]
        public void ResponseLost_TimesOut_RetrySameAccount_OnePlayer()
        {
            _server.LoseResponseCount = 1;
            var (service, _) = Launch();

            Assert.AreEqual(AuthState.SignedIn, service.AuthState);
            Assert.AreEqual(1, _server.PlayerCount, "응답만 유실돼 다시 보내도 같은 사용자 하나");
            Assert.IsFalse(service.CurrentUser.IsNewPlayer, "두 번째 응답에서는 이미 만들어진 사용자");
        }

        [Test]
        public void Banned_Backend_SignsOutLocally()
        {
            var (first, _) = Launch();
            _server.Ban(first.CurrentUser.PlayerId);

            var (second, _) = Launch();

            Assert.AreEqual(AuthState.SignedOut, second.AuthState);
            Assert.IsNull(_playerId);
            Assert.IsNull(AuthSession.Deserialize(_disk.Data), "정지된 계정의 세션으로 오프라인 이어 쓰기를 하지 않는다");
            Assert.AreEqual("BANNED", second.LastSignInError.SdkCode, "자동 로그인이 왜 안 됐는지 게임이 읽는다");
        }

        // ---------------------------------------------------------------- 오프라인

        [Test]
        public void OfflineStart_WithSavedSession_ContinuesOffline()
        {
            var (first, _) = Launch();
            var playerId = first.CurrentUser.PlayerId;
            _server.Offline = true;
            _now = _now.AddDays(1);

            var (second, _) = Launch();

            Assert.AreEqual(AuthState.SignedIn, second.AuthState);
            Assert.IsTrue(second.CurrentUser.IsOffline);
            Assert.AreEqual(playerId, _playerId, "광고·결제가 쓸 사용자 ID는 지난 세션 값");
        }

        [Test]
        public void OfflineStart_WithoutSession_SignedOut()
        {
            _server.Offline = true;
            var (service, _) = Launch();

            Assert.AreEqual(AuthState.SignedOut, service.AuthState);
            Assert.IsNull(_playerId);
        }

        [Test]
        public void OfflineStart_WithExpiredSession_SignedOut()
        {
            Launch();
            _server.Offline = true;
            _now = _now.AddDays(8);

            var (second, _) = Launch();

            Assert.AreEqual(AuthState.SignedOut, second.AuthState, "만료된 세션은 오프라인 이어 쓰기에 쓰지 않는다");
            Assert.IsNull(_playerId);
        }

        [Test]
        public void Offline_ThenServerBack_SignInVerifies()
        {
            Launch();
            _server.Offline = true;
            var (service, _) = Launch();
            Assert.IsTrue(service.CurrentUser.IsOffline);

            var users = new List<AuthUser>();
            service.UserChanged += users.Add;
            var stillOffline = Run(service.SignInAsync(false));
            Assert.IsTrue(stillOffline.IsSuccess, "서버에 여전히 닿지 않으면 오프라인 사용자로 계속한다");
            Assert.IsTrue(service.CurrentUser.IsOffline, "서버 확인 전까지 오프라인 표시");
            Assert.AreEqual(AuthState.SignedIn, service.AuthState);
            Assert.AreEqual(0, users.Count, "그대로 오프라인이면 알리지 않는다");

            _server.Offline = false;
            var online = Run(service.SignInAsync(false));

            Assert.IsTrue(online.IsSuccess);
            Assert.IsFalse(service.CurrentUser.IsOffline);
            Assert.AreEqual(1, users.Count, "오프라인 → 서버 확인도 사용자 변경으로 알린다");
        }

        // ---------------------------------------------------------------- 입력과 순서

        [Test]
        public void SecondSignIn_WhileSigningIn_NotReady()
        {
            _autoSignIn = false;
            var (service, sdk) = Launch();
            var pending = new AwaitableCompletionSource();
            sdk.SignInDelaySeconds = 1f;
            sdk.Delay = _ => pending.Awaitable;

            var first = service.SignInAsync();
            var second = Run(service.SignInAsync());

            Assert.AreEqual(ErrorKind.NotReady, second.Error.Kind);
            pending.SetResult();
            Assert.IsTrue(Run(first).IsSuccess);
        }

        [Test]
        public void SignOutDuringSignIn_LateResultDiscarded()
        {
            _autoSignIn = false;
            var (service, sdk) = Launch();
            var pending = new AwaitableCompletionSource();
            sdk.SignInDelaySeconds = 1f;
            sdk.Delay = _ => pending.Awaitable;

            var signIn = service.SignInAsync();
            Assert.IsTrue(Run(service.SignOutAsync()).IsSuccess);
            pending.SetResult();
            var result = Run(signIn);

            Assert.AreEqual(ErrorKind.Cancelled, result.Error.Kind);
            Assert.AreEqual(AuthState.SignedOut, service.AuthState);
            Assert.IsNull(_playerId);
            Assert.AreEqual(0, _server.VerifyRequestCount, "늦게 온 SDK 결과로 서버 검증을 하지 않는다");
        }

        [Test]
        public void SignOutDuringAutoSignIn_CancelsIt_InitStillSucceeds()
        {
            var pending = new AwaitableCompletionSource();
            var sdk = new FakeAuthProvider(new ProviderContext(AuthCategory.Id, "fake", null, new PlayerContext()))
            {
                SilentDelaySeconds = 1f,
                Delay = _ => pending.Awaitable,
            };
            var service = new AuthService(sdk, new AuthDependencies
            {
                Backend = () => _server,
                Store = () => _disk,
                SetPlayerId = id => _playerId = id,
                UtcNow = () => _now,
                // 창 없는 로그인 제한 시간이 먼저 끝나지 않게 서비스 쪽 대기는 끝나지 않는다.
                Delay = _ => new AwaitableCompletionSource().Awaitable,
            });

            var init = service.InitializeAsync();
            Assert.IsFalse(init.GetAwaiter().IsCompleted, "자동 로그인이 걸리는 동안 초기화는 끝나지 않는다");
            Assert.AreEqual(ErrorKind.NotReady, Run(service.SignInAsync()).Error.Kind, "자동 로그인 중 로그인 요청은 진행 중");

            Assert.IsTrue(Run(service.SignOutAsync()).IsSuccess, "제공사가 준비됐으면 자동 로그인 중에도 로그아웃할 수 있다");
            pending.SetResult();

            Assert.IsTrue(Run(init).IsSuccess);
            Assert.AreEqual(AuthState.SignedOut, service.AuthState);
            Assert.IsNull(_playerId);
            Assert.AreEqual(0, _server.VerifyRequestCount, "취소된 자동 로그인은 서버 검증을 하지 않는다");
        }

        [Test]
        public void SignOut_ClearsPlayer_AndNoAutoSignInNextLaunch()
        {
            var (service, _) = Launch();
            var users = new List<AuthUser>();
            service.UserChanged += users.Add;

            Assert.IsTrue(Run(service.SignOutAsync()).IsSuccess);
            Assert.IsNull(_playerId);
            Assert.AreEqual(1, users.Count);
            Assert.IsNull(users[0]);

            var (next, _) = Launch();
            Assert.AreEqual(AuthState.SignedOut, next.AuthState, "직접 로그아웃했으면 다음 실행에서 자동 로그인하지 않는다");

            Assert.IsTrue(Run(next.SignInAsync()).IsSuccess, "로그인 버튼으로는 다시 로그인한다");
            Assert.IsNull(next.LastSignInError, "성공하면 실패 사유를 지운다");
            var (third, _) = Launch();
            Assert.AreEqual(AuthState.SignedIn, third.AuthState, "다시 로그인하면 자동 로그인이 돌아온다");
        }

        // ---------------------------------------------------------------- 계정 바뀜

        [Test]
        public void AccountSwitchedInSdk_NewPlayer_SessionReplaced()
        {
            var (first, _) = Launch();
            var firstPlayer = first.CurrentUser.PlayerId;

            FakeAuthProvider.SwitchAccount("steam-user-2");
            _server.Offline = false;
            var (second, _) = Launch();

            Assert.AreNotEqual(firstPlayer, second.CurrentUser.PlayerId);
            Assert.AreEqual("steam-user-2", AuthSession.Deserialize(_disk.Data).ProviderUserId);
        }

        [Test]
        public void AccountSwitchedInSdk_WhileOffline_DoesNotUseOtherAccountsSession()
        {
            Launch();
            FakeAuthProvider.SwitchAccount("steam-user-2");
            _server.Offline = true;

            var (second, _) = Launch();

            Assert.AreEqual(AuthState.SignedOut, second.AuthState, "다른 계정의 세션으로 오프라인 이어 쓰기를 하지 않는다");
            Assert.IsNull(_playerId);
        }

        [Test]
        public void ProviderToken_RequiresSignIn()
        {
            _autoSignIn = false;
            var (service, _) = Launch();
            Assert.AreEqual(ErrorKind.NotReady, Run(service.GetProviderTokenAsync()).Error.Kind);

            Run(service.SignInAsync(false));
            var token = Run(service.GetProviderTokenAsync(true));

            Assert.IsTrue(token.IsSuccess);
            StringAssert.StartsWith("fake-token|", token.Value);
        }
    }
}
