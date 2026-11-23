using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Auth;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Auth
{
    /// <summary>
    /// 프로세스 안에서 도는 가짜 로그인 검증 서버 (SPEC 7.1의 계정 부분).
    /// - 가짜 계정 제공사의 토큰(fake-token|사용자ID|번호[|expired])을 검증한다. 다른 제공사 토큰은 형식만 보지 않고 통과시킨다.
    /// - 제공사 사용자 하나에 게임 사용자 ID 하나를 묶는다. 처음 보면 새로 만든다.
    /// - 처리 전 실패, 응답 유실, 응답 지연, 토큰 거절, 정지 계정을 주입할 수 있다.
    /// </summary>
    public sealed class FakeAuthBackend : IAuthBackend
    {
        private readonly Dictionary<string, string> _players = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _banned = new HashSet<string>(StringComparer.Ordinal);
        private int _playerSequence;
        private int _sessionSequence;

        /// <summary>다음 N번 요청은 처리하지 않고 Network 오류.</summary>
        public int FailBeforeProcessCount { get; set; }

        /// <summary>다음 N번 요청은 처리는 하고 응답을 돌려주지 않는다.</summary>
        public int LoseResponseCount { get; set; }

        /// <summary>서버에 계속 닿지 않는다(오프라인).</summary>
        public bool Offline { get; set; }

        /// <summary>모든 토큰을 위조로 보고 거절한다 (Backend, INVALID_TOKEN).</summary>
        public bool RejectTokens { get; set; }

        /// <summary>발급하는 서버 세션의 유효 시간. 오프라인 이어 쓰기의 기준이다.</summary>
        public float SessionLifetimeSeconds { get; set; } = 7 * 24 * 3600f;

        public float ResponseDelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public int VerifyRequestCount { get; private set; }

        public int PlayerCount => _players.Count;

        /// <summary>이 제공사 사용자에 묶인 게임 사용자 ID. 없으면 null.</summary>
        public string PlayerOf(string providerId, string providerUserId) =>
            _players.TryGetValue(Key(providerId, providerUserId), out var id) ? id : null;

        /// <summary>게임 사용자를 정지한다 (Backend, BANNED).</summary>
        public void Ban(string playerId) => _banned.Add(playerId);

        public void Unban(string playerId) => _banned.Remove(playerId);

        /// <summary>주입한 실패와 정지를 끈다. 사용자 묶음은 남긴다.</summary>
        public void ResetScenario()
        {
            _banned.Clear();
            FailBeforeProcessCount = 0;
            LoseResponseCount = 0;
            Offline = false;
            RejectTokens = false;
            ResponseDelaySeconds = 0f;
        }

        /// <summary>서버 상태(사용자 묶음, 정지)를 지운다. 앱 재시작 시나리오에서는 지우지 않는다.</summary>
        public void ResetServerState()
        {
            _players.Clear();
            _banned.Clear();
            _playerSequence = 0;
            VerifyRequestCount = 0;
        }

        public Awaitable<Result<AuthVerification>> VerifyLoginAsync(AuthVerifyRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            VerifyRequestCount++;

            if (Offline) return Respond(Result<AuthVerification>.Fail(ErrorKind.Network, "Fake auth server unreachable (offline)."));

            if (FailBeforeProcessCount > 0)
            {
                FailBeforeProcessCount--;
                return Respond(Result<AuthVerification>.Fail(ErrorKind.Network, "Fake auth server unreachable."));
            }

            var result = Process(request);

            if (LoseResponseCount > 0)
            {
                LoseResponseCount--;
                return AwaitableUtil.Never<Result<AuthVerification>>();
            }

            return Respond(result);
        }

        private Result<AuthVerification> Process(AuthVerifyRequest request)
        {
            if (RejectTokens || string.IsNullOrEmpty(request.Token) || string.IsNullOrEmpty(request.ProviderUserId))
            {
                return Result<AuthVerification>.Fail(ErrorKind.Backend, "Token rejected.", null, "INVALID_TOKEN");
            }

            if (request.Token.StartsWith("fake-token|", StringComparison.Ordinal))
            {
                var parts = request.Token.Split('|');
                if (parts.Length < 3 || parts[1] != request.ProviderUserId)
                {
                    return Result<AuthVerification>.Fail(ErrorKind.Backend, "Token does not belong to this user.", null, "INVALID_TOKEN");
                }

                if (parts.Length >= 4 && parts[3] == "expired")
                {
                    return Result<AuthVerification>.Fail(ErrorKind.Backend, "Token expired.", null, "TOKEN_EXPIRED");
                }
            }

            var key = Key(request.ProviderId, request.ProviderUserId);
            var isNew = !_players.TryGetValue(key, out var playerId);
            if (isNew)
            {
                playerId = $"player-{++_playerSequence:0000}";
                _players[key] = playerId;
            }

            if (_banned.Contains(playerId))
            {
                return Result<AuthVerification>.Fail(ErrorKind.Backend, $"Player '{playerId}' is banned.", null, "BANNED");
            }

            return Result<AuthVerification>.Ok(new AuthVerification(playerId, $"session-{++_sessionSequence}", SessionLifetimeSeconds, isNew));
        }

        private static string Key(string providerId, string providerUserId) => providerId + ":" + providerUserId;

        private Awaitable<Result<T>> Respond<T>(Result<T> result)
        {
            if (ResponseDelaySeconds <= 0f) return AwaitableUtil.Completed(result);
            return RespondLaterAsync(result);
        }

        private async Awaitable<Result<T>> RespondLaterAsync<T>(Result<T> result)
        {
            await Delay(ResponseDelaySeconds);
            return result;
        }
    }
}
