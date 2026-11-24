using Frenil.PlatformServices.Vendors.FirebaseWeb;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Auth.FirebaseWeb
{
    /// <summary>
    /// WebGL용 Firebase 계정 제공사 (SPEC 6.1, M2). Firebase JS SDK의 익명 로그인.
    /// 브라우저가 로그인을 기억(IndexedDB)하므로 다시 열면 같은 uid다. Google 팝업 로그인은 선택 범위라 넣지 않았다.
    /// 에디터와 다른 플랫폼에서는 초기화가 NotSupported로 끝난다.
    /// </summary>
    public sealed class FirebaseWebAuthProvider : AuthProviderBase
    {
        public const string Id = "firebase-web";

        [Preserve]
        public FirebaseWebAuthProvider(ProviderContext context)
            : base(context)
        {
        }

        public override Awaitable<Result> InitializeAsync() => FirebaseWebBridge.InitializeAsync(ProviderId);

        public override async Awaitable<Result<ProviderCredential>> SignInAsync(bool interactive) => ToCredential(await FirebaseWebBridge.SignInAsync());

        public override async Awaitable<Result<ProviderCredential>> GetCredentialAsync(bool forceRefresh) =>
            ToCredential(await FirebaseWebBridge.GetTokenAsync(forceRefresh));

        public override async Awaitable<Result> SignOutAsync()
        {
            var reply = await FirebaseWebBridge.SignOutAsync();
            return reply.ok ? Result.Success : Result.Fail(ErrorKind.Sdk, reply.message, ProviderId, reply.code);
        }

        private Result<ProviderCredential> ToCredential(FirebaseWebReply reply)
        {
            if (reply.ok) return Result<ProviderCredential>.Ok(new ProviderCredential(reply.uid, reply.token, reply.anonymous, reply.name));

            // JS 오류 코드: auth/network-request-failed 등.
            var kind = reply.code == "auth/network-request-failed" ? ErrorKind.Network
                : reply.code == "NO_USER" || reply.code == "FIREBASE_WEB_NOT_INITIALIZED" ? ErrorKind.NotReady
                : reply.code == "FIREBASE_WEB_PLATFORM" ? ErrorKind.NotSupported
                : ErrorKind.Sdk;
            return Result<ProviderCredential>.Fail(kind, reply.message, ProviderId, reply.code);
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AuthCategory.Id, Id, context => new FirebaseWebAuthProvider(context));
        }
    }
}
