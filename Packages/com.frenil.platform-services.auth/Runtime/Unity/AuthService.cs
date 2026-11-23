using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Auth
{
    /// <summary>계정 서비스가 쓰는 바깥 값. 기본값은 PlatformAuth 설정을 읽고, 테스트는 갈아 끼운다.</summary>
    internal sealed class AuthDependencies
    {
        public Func<IAuthBackend> Backend = () => PlatformAuth.Backend;
        public Func<IAuthSessionStore> Store = () => PlatformAuth.Store;
        public Func<bool> AutoSignIn = () => PlatformAuth.AutoSignIn;
        public Action<string> SetPlayerId = id => PlatformServices.Player.SetPlayerId(id);
        public Func<DateTime> UtcNow = () => DateTime.UtcNow;
        public Func<float, Awaitable> Delay = AwaitableUtil.RealtimeDelay;
        public float RequestTimeoutSeconds = 10f;

        /// <summary>창 없는 로그인의 제한 시간. 창을 띄우는 로그인은 사용자가 오래 머물 수 있어 제한하지 않는다.</summary>
        public float SilentSignInTimeoutSeconds = 15f;

        /// <summary>서버 검증이 Network로 실패하면 다시 보내는 횟수.</summary>
        public int VerifyRetries = 1;

        public float RetryDelaySeconds = 1f;
    }

    /// <summary>
    /// 로그인 흐름 (SPEC 6.1). SDK 로그인 → 서버 검증 → 게임 사용자 ID → PlatformServices.Player.
    /// - 서버에 닿지 않으면 같은 계정의 만료 전 세션으로 오프라인 이어 쓰기를 한다.
    /// - 서버가 토큰 만료라고 하면 새 토큰으로 한 번 다시 보낸다.
    /// - 로그인 중 로그아웃하면 늦게 온 결과는 버린다(세대 번호).
    /// </summary>
    internal sealed class AuthService : PlatformServiceBase, IAuthService
    {
        internal const string SignedOutMarker = "auth-signed-out v1";
        internal const string TokenExpiredCode = "TOKEN_EXPIRED";
        internal const string InteractionRequiredCode = "INTERACTION_REQUIRED";

        private readonly AuthProviderBase _provider;
        private readonly AuthDependencies _deps;
        private IAuthSessionStore _store;
        private AuthSession _saved;
        private int _generation;
        private bool _providerReady;

        public AuthService(AuthProviderBase provider, AuthDependencies deps = null)
            : base(new[] { provider.ProviderId })
        {
            _provider = provider;
            _deps = deps ?? new AuthDependencies();
        }

        public event Action<AuthUser> UserChanged;

        public AuthState AuthState { get; private set; }

        public AuthUser CurrentUser { get; private set; }

        public ServiceError LastSignInError { get; private set; }

        /// <summary>사용자가 직접 로그아웃했다. 다음 실행에서 자동 로그인하지 않는다.</summary>
        internal bool SignedOutByUser { get; private set; }

        private long Now => _deps.UtcNow().Ticks;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _store = _deps.Store() ?? new FileAuthSessionStore();
            var text = LoadSafe();
            SignedOutByUser = text == SignedOutMarker;
            _saved = AuthSession.Deserialize(text);

            Result init;
            try
            {
                init = await _provider.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                init = Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }

            if (!init.IsSuccess) return init;

            // 제공사가 준비되면 자동 로그인 중에도 로그아웃(자동 로그인 취소)과 로그인 요청을 받는다.
            _providerReady = true;

            // 자동 로그인 실패는 초기화 실패가 아니다. 게임이 로그인 버튼을 보여 준다.
            if (_deps.AutoSignIn() && !SignedOutByUser && _deps.Backend() != null)
            {
                var signIn = await SignInCoreAsync(false);
                if (!signIn.IsSuccess) Log($"Auto sign-in did not complete: {signIn.Error}");
            }

            return Result.Success;
        }

        public Awaitable<Result<AuthUser>> SignInAsync(bool interactive = true)
        {
            if (!_providerReady)
            {
                return AwaitableUtil.Completed(Fail(ErrorKind.NotReady, "Auth service is not initialized."));
            }

            return SignInCoreAsync(interactive);
        }

        public async Awaitable<Result> SignOutAsync()
        {
            if (!_providerReady) return Result.Fail(ErrorKind.NotReady, "Auth service is not initialized.");

            // 진행 중인 로그인의 결과는 버린다.
            _generation++;

            Result result;
            try
            {
                result = await _provider.SignOutAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                result = Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }

            // SDK 로그아웃이 실패해도 게임 쪽 로그인은 지운다.
            _saved = null;
            SignedOutByUser = true;
            Save(SignedOutMarker);
            ClearUser();
            return result;
        }

        public async Awaitable<Result<string>> GetProviderTokenAsync(bool forceRefresh = false)
        {
            if (CurrentUser == null) return Result<string>.Fail(ErrorKind.NotReady, "Not signed in.");

            var credential = await CallProviderAsync(() => _provider.GetCredentialAsync(forceRefresh));
            return credential.IsSuccess ? Result<string>.Ok(credential.Value.Token) : Result<string>.Fail(credential.Error);
        }

        private async Awaitable<Result<AuthUser>> SignInCoreAsync(bool interactive)
        {
            var backend = _deps.Backend();
            if (backend == null) return Fail(ErrorKind.NotSupported, "No auth backend. Call PlatformAuth.Configure first.");

            if (AuthState == AuthState.SigningIn) return Fail(ErrorKind.NotReady, "Another sign-in is in progress.");
            if (CurrentUser != null && !CurrentUser.IsOffline) return Result<AuthUser>.Ok(CurrentUser);

            var generation = ++_generation;
            AuthState = AuthState.SigningIn;
            try
            {
                var result = await SignInStepsAsync(interactive, backend, generation);
                LastSignInError = result.IsSuccess ? null : result.Error;
                return result;
            }
            finally
            {
                // 실패하면 이전 상태로 돌린다(오프라인 사용자는 그대로 남는다). 로그아웃이 끼어들었으면 건드리지 않는다.
                if (generation == _generation && AuthState == AuthState.SigningIn)
                {
                    AuthState = CurrentUser != null ? AuthState.SignedIn : AuthState.SignedOut;
                }
            }
        }

        private async Awaitable<Result<AuthUser>> SignInStepsAsync(bool interactive, IAuthBackend backend, int generation)
        {
            // 1. SDK 로그인.
            var signIn = interactive
                ? await CallProviderAsync(() => _provider.SignInAsync(true))
                : await AwaitableUtil.WithTimeout(CallProviderAsync(() => _provider.SignInAsync(false)), _deps.SilentSignInTimeoutSeconds,
                    () => Result<ProviderCredential>.Fail(ErrorKind.Network, "Silent sign-in timed out.", _provider.ProviderId),
                    _deps.Delay);

            if (generation != _generation) return SignedOutDuringSignIn();
            if (!signIn.IsSuccess) return Result<AuthUser>.Fail(signIn.Error);

            var credential = signIn.Value;
            var check = SessionPolicy.Check(_saved, _provider.ProviderId, credential.ProviderUserId, Now);

            // 2. 서버 검증.
            var verify = await VerifyAsync(credential, backend, generation);
            if (generation != _generation) return SignedOutDuringSignIn();

            if (!verify.IsSuccess)
            {
                // 서버에 닿지 않음: 같은 계정의 만료 전 세션이면 오프라인으로 이어 쓴다.
                if (verify.Error.Kind == ErrorKind.Network && check == SessionCheck.Usable)
                {
                    var offline = new AuthUser(_saved.PlayerId, _provider.ProviderId, credential.ProviderUserId, credential.IsAnonymous,
                        credential.DisplayName, false, true);
                    Log($"Server unreachable. Continuing offline as {offline.PlayerId}. Last: {verify.Error}");
                    SetUser(offline);
                    return Result<AuthUser>.Ok(offline);
                }

                // 서버 거절(위조 토큰, 정지 계정): 남은 로그인도 지운다.
                if (verify.Error.Kind == ErrorKind.Backend)
                {
                    _saved = null;
                    Save(string.Empty);
                    ClearUser();
                }

                return Result<AuthUser>.Fail(verify.Error);
            }

            // 3. 게임 사용자 ID 확정과 세션 저장. 계정이 바뀌었으면 지난 세션을 덮어쓴다.
            var value = verify.Value;
            var expires = Now + TimeSpan.FromSeconds(Math.Max(0f, value.ExpiresInSeconds)).Ticks;
            _saved = new AuthSession(value.PlayerId, _provider.ProviderId, credential.ProviderUserId, value.SessionToken, Now, expires);
            SignedOutByUser = false;
            Save(_saved.Serialize());

            var user = new AuthUser(value.PlayerId, _provider.ProviderId, credential.ProviderUserId, credential.IsAnonymous,
                credential.DisplayName, value.IsNewPlayer, false);
            SetUser(user);
            return Result<AuthUser>.Ok(user);
        }

        private async Awaitable<Result<AuthVerification>> VerifyAsync(ProviderCredential credential, IAuthBackend backend, int generation)
        {
            var request = new AuthVerifyRequest(_provider.ProviderId, credential.ProviderUserId, credential.Token);
            var refreshed = false;
            var networkFailures = 0;

            while (true)
            {
                Result<AuthVerification> result;
                try
                {
                    result = await AwaitableUtil.WithTimeout(backend.VerifyLoginAsync(request), _deps.RequestTimeoutSeconds,
                        () => Result<AuthVerification>.Fail(ErrorKind.Network,
                            $"Verify login timed out after {_deps.RequestTimeoutSeconds:0.#}s."), _deps.Delay);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    result = Result<AuthVerification>.Fail(ErrorKind.Network, e.Message);
                }

                if (result.IsSuccess || generation != _generation) return result;

                // 토큰 만료: 새 토큰으로 한 번만 다시 보낸다.
                if (result.Error.Kind == ErrorKind.Backend && result.Error.SdkCode == TokenExpiredCode && !refreshed)
                {
                    refreshed = true;
                    var fresh = await CallProviderAsync(() => _provider.GetCredentialAsync(true));
                    if (generation != _generation) return result;
                    if (!fresh.IsSuccess) return Result<AuthVerification>.Fail(fresh.Error);

                    request = new AuthVerifyRequest(_provider.ProviderId, fresh.Value.ProviderUserId, fresh.Value.Token);
                    continue;
                }

                if (result.Error.Kind == ErrorKind.Network && networkFailures < _deps.VerifyRetries)
                {
                    networkFailures++;
                    await _deps.Delay(_deps.RetryDelaySeconds);
                    if (generation != _generation) return result;
                    continue;
                }

                return result;
            }
        }

        private async Awaitable<Result<ProviderCredential>> CallProviderAsync(Func<Awaitable<Result<ProviderCredential>>> call)
        {
            try
            {
                return await call();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result<ProviderCredential>.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }
        }

        private void SetUser(AuthUser user)
        {
            // 오프라인 사용자로 다시 이어 쓰는 경우처럼 바뀐 게 없으면 알리지 않는다.
            var unchanged = CurrentUser != null && CurrentUser.PlayerId == user.PlayerId && CurrentUser.IsOffline == user.IsOffline;
            CurrentUser = user;
            AuthState = AuthState.SignedIn;
            _deps.SetPlayerId(user.PlayerId);
            if (unchanged) return;

            Raise(user);
            PlatformEvents.Emit(AuthCategory.Id, PlatformEvents.Names.Login, new Dictionary<string, object>
            {
                { "provider", user.ProviderId },
                { "new_player", user.IsNewPlayer },
                { "offline", user.IsOffline },
            });
        }

        private void ClearUser()
        {
            var had = CurrentUser != null;
            CurrentUser = null;
            AuthState = AuthState.SignedOut;
            _deps.SetPlayerId(null);
            if (had) Raise(null);
        }

        private void Raise(AuthUser user)
        {
            try
            {
                UserChanged?.Invoke(user);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private Result<AuthUser> SignedOutDuringSignIn()
        {
            return Fail(ErrorKind.Cancelled, "Signed out while signing in. The late result was discarded.");
        }

        private string LoadSafe()
        {
            try
            {
                return _store.Load();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        private void Save(string data)
        {
            try
            {
                _store.Save(data);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private Result<AuthUser> Fail(ErrorKind kind, string message) => Result<AuthUser>.Fail(kind, message, _provider.ProviderId);

        private static void Log(string message)
        {
            if (Debug.isDebugBuild) Debug.Log($"[PlatformServices.Auth] {message}");
        }
    }

    internal sealed class UnsupportedAuthService : UnsupportedServiceBase, IAuthService
    {
        public UnsupportedAuthService() : base(AuthCategory.Id)
        {
        }

        public event Action<AuthUser> UserChanged
        {
            add { }
            remove { }
        }

        public AuthState AuthState => AuthState.SignedOut;

        public AuthUser CurrentUser => null;

        public ServiceError LastSignInError => null;

        public Awaitable<Result<AuthUser>> SignInAsync(bool interactive = true) =>
            Completed(Result<AuthUser>.Fail(NotSupportedResult().Error));

        public Awaitable<Result> SignOutAsync() => Completed(NotSupportedResult());

        public Awaitable<Result<string>> GetProviderTokenAsync(bool forceRefresh = false) =>
            Completed(Result<string>.Fail(NotSupportedResult().Error));
    }
}
