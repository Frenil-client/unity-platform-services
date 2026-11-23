namespace Frenil.PlatformServices.Auth
{
    public static class AuthCategory
    {
        public static readonly string Id = "auth";
    }

    public enum AuthState
    {
        SignedOut = 0,
        SigningIn,
        SignedIn,
    }

    /// <summary>제공사(SDK) 로그인 결과. 서버 검증 전이다.</summary>
    public sealed class ProviderCredential
    {
        public ProviderCredential(string providerUserId, string token, bool isAnonymous, string displayName = null)
        {
            ProviderUserId = providerUserId;
            Token = token;
            IsAnonymous = isAnonymous;
            DisplayName = displayName;
        }

        /// <summary>제공사 쪽 사용자 ID (Firebase uid, SteamID 등).</summary>
        public string ProviderUserId { get; }

        /// <summary>게임 서버가 검증할 토큰 (Firebase ID 토큰, Steam 인증 티켓 등).</summary>
        public string Token { get; }

        public bool IsAnonymous { get; }

        public string DisplayName { get; }
    }

    /// <summary>게임 코드가 받는 로그인 사용자. 서버가 확인한 뒤(또는 오프라인 이어 쓰기)에만 만들어진다.</summary>
    public sealed class AuthUser
    {
        public AuthUser(string playerId, string providerId, string providerUserId, bool isAnonymous, string displayName,
            bool isNewPlayer, bool isOffline)
        {
            PlayerId = playerId;
            ProviderId = providerId;
            ProviderUserId = providerUserId;
            IsAnonymous = isAnonymous;
            DisplayName = displayName;
            IsNewPlayer = isNewPlayer;
            IsOffline = isOffline;
        }

        /// <summary>게임 서버의 사용자 ID. PlatformServices.Player에도 같은 값이 들어간다.</summary>
        public string PlayerId { get; }

        public string ProviderId { get; }

        public string ProviderUserId { get; }

        public bool IsAnonymous { get; }

        public string DisplayName { get; }

        /// <summary>서버가 이번 로그인에서 새 사용자를 만들었다.</summary>
        public bool IsNewPlayer { get; }

        /// <summary>
        /// 서버에 닿지 않아 지난 세션으로 이어 쓰는 중이다. 서버 요청(광고 보상, 결제 지급)은 실패할 수 있다.
        /// 다시 SignInAsync를 부르면 서버 확인을 시도한다.
        /// </summary>
        public bool IsOffline { get; }

        public override string ToString() =>
            $"{PlayerId} ({ProviderId}:{ProviderUserId}{(IsAnonymous ? ", anonymous" : string.Empty)}{(IsOffline ? ", offline" : string.Empty)})";
    }
}
