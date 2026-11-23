using System.IO;
using UnityEngine;

namespace Frenil.PlatformServices.Auth
{
    public sealed class AuthVerifyRequest
    {
        public AuthVerifyRequest(string providerId, string providerUserId, string token)
        {
            ProviderId = providerId;
            ProviderUserId = providerUserId;
            Token = token;
        }

        public string ProviderId { get; }

        public string ProviderUserId { get; }

        public string Token { get; }
    }

    public sealed class AuthVerification
    {
        public AuthVerification(string playerId, string sessionToken, float expiresInSeconds, bool isNewPlayer)
        {
            PlayerId = playerId;
            SessionToken = sessionToken;
            ExpiresInSeconds = expiresInSeconds;
            IsNewPlayer = isNewPlayer;
        }

        public string PlayerId { get; }

        public string SessionToken { get; }

        /// <summary>서버 세션 유효 시간. 이 안에서는 서버에 닿지 않아도 오프라인으로 이어 쓴다.</summary>
        public float ExpiresInSeconds { get; }

        public bool IsNewPlayer { get; }
    }

    /// <summary>
    /// 게임 서버의 로그인 검증 API (SPEC 6.1: SDK 토큰 → 서버 검증 → 게임 사용자 ID).
    /// 제공사 사용자 ID 하나에 게임 사용자 ID 하나를 묶는다. 처음 보는 제공사 사용자면 새로 만든다.
    /// 토큰 위조, 정지 계정은 ErrorKind.Backend(INVALID_TOKEN, BANNED), 토큰 만료는 Backend(TOKEN_EXPIRED),
    /// 통신 문제는 ErrorKind.Network로 돌려준다.
    /// </summary>
    public interface IAuthBackend
    {
        Awaitable<Result<AuthVerification>> VerifyLoginAsync(AuthVerifyRequest request);
    }

    /// <summary>마지막 로그인 세션 저장소.</summary>
    public interface IAuthSessionStore
    {
        string Load();

        void Save(string data);
    }

    public sealed class FileAuthSessionStore : IAuthSessionStore
    {
        public FileAuthSessionStore(string path = null)
        {
            Path = path ?? System.IO.Path.Combine(Application.persistentDataPath, "platform-services", "auth-session.txt");
        }

        public string Path { get; }

        public string Load() => File.Exists(Path) ? File.ReadAllText(Path) : null;

        public void Save(string data)
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(Path, data ?? string.Empty);
        }
    }

    public sealed class MemoryAuthSessionStore : IAuthSessionStore
    {
        public string Data { get; set; }

        public string Load() => Data;

        public void Save(string data) => Data = data;
    }
}
