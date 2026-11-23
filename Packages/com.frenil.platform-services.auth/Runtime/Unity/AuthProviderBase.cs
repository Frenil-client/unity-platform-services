using UnityEngine;

namespace Frenil.PlatformServices.Auth
{
    /// <summary>
    /// 계정 제공사 어댑터의 기반. 새 제공사는 이것을 상속하고 ProviderRegistry에 등록한다.
    /// 제공사는 SDK 로그인과 토큰 발급만 한다. 서버 검증과 게임 사용자 ID는 서비스가 맡는다.
    /// SDK 콜백은 메인 스레드로 넘긴 뒤 결과를 돌려준다.
    /// </summary>
    public abstract class AuthProviderBase : IProvider
    {
        protected AuthProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>
        /// SDK 로그인. interactive가 false면 창을 띄우지 않는다(지난 로그인 복원, 익명 로그인, Steam 자동 로그인).
        /// 창이 필요하면 NotReady(INTERACTION_REQUIRED). 사용자가 창을 닫으면 Cancelled.
        /// </summary>
        public abstract Awaitable<Result<ProviderCredential>> SignInAsync(bool interactive);

        /// <summary>이미 로그인한 SDK 사용자의 토큰을 다시 받는다. forceRefresh면 캐시된 토큰을 쓰지 않는다.</summary>
        public abstract Awaitable<Result<ProviderCredential>> GetCredentialAsync(bool forceRefresh);

        public abstract Awaitable<Result> SignOutAsync();
    }
}
