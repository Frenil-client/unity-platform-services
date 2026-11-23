using System;
using System.Text;

namespace Frenil.PlatformServices.Auth
{
    /// <summary>
    /// 서버가 마지막으로 확인해 준 로그인. 디스크에 저장해 두고 오프라인 시작과 계정 바뀜 판단에 쓴다.
    /// SessionToken은 게임 서버 세션 값이다. 제공사(SDK) 토큰은 저장하지 않는다.
    /// </summary>
    public sealed class AuthSession
    {
        private const string Header = "auth-session v1";

        public AuthSession(string playerId, string providerId, string providerUserId, string sessionToken, long verifiedAtTicks,
            long expiresAtTicks)
        {
            PlayerId = playerId;
            ProviderId = providerId;
            ProviderUserId = providerUserId;
            SessionToken = sessionToken;
            VerifiedAtTicks = verifiedAtTicks;
            ExpiresAtTicks = expiresAtTicks;
        }

        public string PlayerId { get; }

        public string ProviderId { get; }

        /// <summary>제공사 쪽 사용자 ID (Firebase uid, SteamID 등).</summary>
        public string ProviderUserId { get; }

        public string SessionToken { get; }

        public long VerifiedAtTicks { get; }

        /// <summary>서버 세션 만료 시각. 지나면 오프라인 시작에 쓰지 않는다.</summary>
        public long ExpiresAtTicks { get; }

        public bool IsSameAccount(string providerId, string providerUserId)
        {
            return string.Equals(ProviderId, providerId, StringComparison.Ordinal) &&
                   string.Equals(ProviderUserId, providerUserId, StringComparison.Ordinal);
        }

        public string Serialize()
        {
            return string.Join("\n", Header, string.Join("\t", Encode(PlayerId), Encode(ProviderId), Encode(ProviderUserId),
                Encode(SessionToken), VerifiedAtTicks.ToString(), ExpiresAtTicks.ToString()));
        }

        /// <summary>읽을 수 없는 값이면 null. 저장 파일이 깨져도 로그인 흐름은 막히지 않는다(다시 서버 확인).</summary>
        public static AuthSession Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                var lines = text.Split('\n');
                if (lines.Length < 2 || lines[0].TrimEnd('\r') != Header) return null;

                var f = lines[1].TrimEnd('\r').Split('\t');
                if (f.Length < 6) return null;

                var playerId = Decode(f[0]);
                if (string.IsNullOrEmpty(playerId)) return null;

                return new AuthSession(playerId, Decode(f[1]), Decode(f[2]), Decode(f[3]), long.Parse(f[4]), long.Parse(f[5]));
            }
            catch (FormatException)
            {
                return null;
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));

        private static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
    }

    /// <summary>저장된 세션을 이번 로그인에 쓸 수 있는지.</summary>
    public enum SessionCheck
    {
        /// <summary>저장된 세션 없음.</summary>
        None = 0,

        /// <summary>같은 계정, 만료 전. 서버에 닿지 않을 때 오프라인으로 이어 쓸 수 있다.</summary>
        Usable,

        /// <summary>같은 계정이지만 만료됐다. 서버 확인 없이는 쓰지 않는다.</summary>
        Expired,

        /// <summary>제공사 쪽 계정이 바뀌었다(다른 Steam 계정, 다른 Firebase 사용자). 버리고 새로 확인한다.</summary>
        DifferentAccount,
    }

    public static class SessionPolicy
    {
        public static SessionCheck Check(AuthSession saved, string providerId, string providerUserId, long nowTicks)
        {
            if (saved == null) return SessionCheck.None;
            if (!saved.IsSameAccount(providerId, providerUserId)) return SessionCheck.DifferentAccount;
            return nowTicks < saved.ExpiresAtTicks ? SessionCheck.Usable : SessionCheck.Expired;
        }
    }
}
