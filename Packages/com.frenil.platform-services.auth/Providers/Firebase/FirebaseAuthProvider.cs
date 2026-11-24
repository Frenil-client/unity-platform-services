using System;
using Firebase;
using Firebase.Auth;
using Frenil.PlatformServices.Vendors.Firebase;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Auth.Firebase
{
    /// <summary>
    /// Firebase 계정 제공사 (SPEC 6.1). 익명 로그인이 기본이다.
    /// - 창 없는 로그인: Firebase가 기억한 사용자가 있으면 그 사용자, 없으면 익명 사용자를 새로 만든다.
    /// - 창 있는 로그인: Google 계정 연결은 선택 범위라 지금은 창 없는 로그인과 같다.
    /// - 토큰은 Firebase ID 토큰. 게임 서버는 Firebase Admin SDK로 검증한다.
    /// 오류: 네트워크 실패는 Network, 그 밖은 Sdk(sdkCode는 AuthError 이름).
    /// </summary>
    public sealed class FirebaseAuthProvider : AuthProviderBase
    {
        public const string Id = "firebase";

        [Preserve]
        public FirebaseAuthProvider(ProviderContext context)
            : base(context)
        {
        }

        private static FirebaseAuth Auth => FirebaseAuth.DefaultInstance;

        public override Awaitable<Result> InitializeAsync() => FirebaseVendor.InitializeAsync(ProviderId);

        public override async Awaitable<Result<ProviderCredential>> SignInAsync(bool interactive)
        {
            if (!FirebaseVendor.IsInitialized) return NotReady();

            try
            {
                var user = Auth.CurrentUser;
                if (user == null)
                {
                    var signIn = await Auth.SignInAnonymouslyAsync();
                    user = signIn.User;
                }

                return await CredentialOf(user, false);
            }
            catch (Exception e)
            {
                return Fail(e);
            }
        }

        public override async Awaitable<Result<ProviderCredential>> GetCredentialAsync(bool forceRefresh)
        {
            if (!FirebaseVendor.IsInitialized) return NotReady();

            var user = Auth.CurrentUser;
            if (user == null)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.NotReady, "No Firebase user is signed in.", ProviderId, "NO_USER");
            }

            try
            {
                return await CredentialOf(user, forceRefresh);
            }
            catch (Exception e)
            {
                return Fail(e);
            }
        }

        public override Awaitable<Result> SignOutAsync()
        {
            // 익명 사용자는 로그아웃하면 되찾을 수 없다. 다음 로그인은 새 익명 사용자다.
            if (FirebaseVendor.IsInitialized) Auth.SignOut();
            return AwaitableUtil.Completed(Result.Success);
        }

        private async Awaitable<Result<ProviderCredential>> CredentialOf(FirebaseUser user, bool forceRefresh)
        {
            var token = await user.TokenAsync(forceRefresh);
            return Result<ProviderCredential>.Ok(new ProviderCredential(user.UserId, token, user.IsAnonymous, user.DisplayName));
        }

        private Result<ProviderCredential> NotReady() =>
            Result<ProviderCredential>.Fail(ErrorKind.NotReady, "Firebase is not initialized.", ProviderId, "FIREBASE_NOT_INITIALIZED");

        private Result<ProviderCredential> Fail(Exception exception)
        {
            var firebase = FindFirebaseException(exception);
            if (firebase == null)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.Sdk, exception.Message, ProviderId, "FIREBASE_AUTH");
            }

            var error = (AuthError)firebase.ErrorCode;
            var kind = error == AuthError.NetworkRequestFailed ? ErrorKind.Network : ErrorKind.Sdk;
            return Result<ProviderCredential>.Fail(kind, firebase.Message, ProviderId, error.ToString());
        }

        private static FirebaseException FindFirebaseException(Exception exception)
        {
            for (var e = exception; e != null; e = e.InnerException)
            {
                if (e is FirebaseException firebase) return firebase;
                if (e is AggregateException aggregate && aggregate.InnerExceptions.Count > 0) return FindFirebaseException(aggregate.InnerExceptions[0]);
            }

            return null;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AuthCategory.Id, Id, context => new FirebaseAuthProvider(context));
        }
    }
}
