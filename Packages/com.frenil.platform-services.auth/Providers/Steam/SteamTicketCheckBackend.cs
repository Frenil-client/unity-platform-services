using System;
using Frenil.PlatformServices.Vendors.Steamworks;
using Steamworks;
using UnityEngine;

namespace Frenil.PlatformServices.Auth.Steam
{
    /// <summary>
    /// Steam 티켓을 실제로 확인한 뒤 안쪽 서버로 넘기는 로그인 검증 (테스트 앱 480용).
    /// 실제 게임 서버는 Web API(ISteamUserAuth/AuthenticateUserTicket, 퍼블리셔 키)나 게임 서버의 BeginAuthSession으로 확인한다.
    /// 480에는 퍼블리셔 키가 없어, 같은 클라이언트의 SteamUser.BeginAuthSession으로 "Steam이 이 티켓을 이 SteamID의 것으로 인정하는지"를 본다.
    /// 확인에 실패하면 Backend(INVALID_TOKEN)로 거절한다. Steam이 아닌 제공사 요청은 그대로 넘긴다.
    /// </summary>
    public sealed class SteamTicketCheckBackend : IAuthBackend
    {
        private readonly IAuthBackend _inner;
        private readonly float _timeoutSeconds;

        public SteamTicketCheckBackend(IAuthBackend inner, float timeoutSeconds = 10f)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _timeoutSeconds = timeoutSeconds;
        }

        /// <summary>마지막 확인 결과(진단 화면용). 확인 전이면 null.</summary>
        public string LastCheck { get; private set; }

        public async Awaitable<Result<AuthVerification>> VerifyLoginAsync(AuthVerifyRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.ProviderId != SteamAuthProvider.Id) return await _inner.VerifyLoginAsync(request);

            var check = await CheckAsync(request.ProviderUserId, request.Token);
            LastCheck = check.IsSuccess ? "OK" : check.Error.ToString();
            if (!check.IsSuccess) return Result<AuthVerification>.Fail(check.Error);

            return await _inner.VerifyLoginAsync(request);
        }

        private async Awaitable<Result> CheckAsync(string steamIdText, string token)
        {
            if (!SteamworksVendor.IsInitialized)
            {
                return Result.Fail(ErrorKind.Network, "Steamworks is not initialized.", null, "STEAM_NOT_INITIALIZED");
            }

            var ticket = SteamAuthProvider.FromHex(token);
            if (ticket == null || !ulong.TryParse(steamIdText, out var steamId64))
            {
                return Result.Fail(ErrorKind.Backend, "Malformed Steam ticket.", null, "INVALID_TOKEN");
            }

            var steamId = new CSteamID(steamId64);

            // 확인 응답(ValidateAuthTicketResponse_t)은 다음 RunCallbacks에서 오므로, 먼저 부르고 구독해도 놓치지 않는다.
            var begin = SteamUser.BeginAuthSession(ticket, ticket.Length, steamId);
            if (begin != EBeginAuthSessionResult.k_EBeginAuthSessionResultOK)
            {
                SteamUser.EndAuthSession(steamId);
                return Result.Fail(ErrorKind.Backend, $"BeginAuthSession rejected the ticket: {begin}.", null, "INVALID_TOKEN");
            }

            var response = await SteamCallbackWaiter.WaitAsync<ValidateAuthTicketResponse_t, EAuthSessionResponse?>(
                () => { },
                data => data.m_SteamID == steamId,
                data => data.m_eAuthSessionResponse,
                _timeoutSeconds,
                () => null);

            // 확인이 끝나면 세션을 닫는다. 열어 두면 같은 SteamID의 다음 BeginAuthSession이 DuplicateRequest가 된다.
            SteamUser.EndAuthSession(steamId);

            if (response == null)
            {
                return Result.Fail(ErrorKind.Network, $"No ticket validation in {_timeoutSeconds:0.#}s.", null, "STEAM_VALIDATE_TIMEOUT");
            }

            return response == EAuthSessionResponse.k_EAuthSessionResponseOK
                ? Result.Success
                : Result.Fail(ErrorKind.Backend, $"Steam rejected the ticket: {response}.", null, "INVALID_TOKEN");
        }
    }
}
