using System;
using System.Text;
using Frenil.PlatformServices.Vendors.Steamworks;
using Steamworks;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Auth.Steam
{
    /// <summary>
    /// Steam 계정 제공사 (SPEC 6.1). Steam 클라이언트에 로그인한 계정을 그대로 쓰므로 로그인 창이 없다.
    /// 로그인 = 인증 세션 티켓 발급(GetAuthSessionTicket). 토큰은 티켓의 16진 문자열, 제공사 사용자 ID는 SteamID64.
    /// 게임 서버는 이 티켓을 BeginAuthSession(게임 서버) 또는 Web API로 확인한다. 테스트 앱 480에는 서버 키가 없어
    /// 클라이언트 안에서 확인하는 SteamTicketCheckBackend를 함께 제공한다.
    /// </summary>
    public sealed class SteamAuthProvider : AuthProviderBase
    {
        public const string Id = "steam";

        private const int MaxTicketBytes = 1024;

        private HAuthTicket _ticket = HAuthTicket.Invalid;

        [Preserve]
        public SteamAuthProvider(ProviderContext context)
            : base(context)
        {
        }

        private float Timeout => SteamworksSettings.TimeoutOf(Context.Settings);

        public override Awaitable<Result> InitializeAsync()
        {
            return AwaitableUtil.Completed(SteamworksVendor.Initialize(SteamworksSettings.AppIdOf(Context.Settings), ProviderId));
        }

        // Steam에는 게임 안 로그인 창이 없다. interactive여도 지금 Steam 계정으로 티켓만 받는다.
        public override Awaitable<Result<ProviderCredential>> SignInAsync(bool interactive) => IssueTicketAsync();

        public override Awaitable<Result<ProviderCredential>> GetCredentialAsync(bool forceRefresh) => IssueTicketAsync();

        public override Awaitable<Result> SignOutAsync()
        {
            // Steam 계정에서 로그아웃할 수는 없다. 발급한 티켓만 거둔다(서버 쪽 인증 세션이 끝난다).
            CancelTicket();
            return AwaitableUtil.Completed(Result.Success);
        }

        private async Awaitable<Result<ProviderCredential>> IssueTicketAsync()
        {
            if (!SteamworksVendor.IsInitialized)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.NotReady, "Steamworks is not initialized.", ProviderId, "STEAM_NOT_INITIALIZED");
            }

            if (!SteamUser.BLoggedOn())
            {
                return Result<ProviderCredential>.Fail(ErrorKind.Network, "Steam client is offline.", ProviderId, "STEAM_OFFLINE");
            }

            // 이전 티켓은 거둔다. 티켓을 쌓아 두면 Steam이 오래된 세션을 계속 유효하게 본다.
            CancelTicket();

            var buffer = new byte[MaxTicketBytes];
            uint length = 0;
            var ticket = HAuthTicket.Invalid;
            var result = await SteamCallbackWaiter.WaitAsync<GetAuthSessionTicketResponse_t, EResult?>(
                () =>
                {
                    // 상대를 정하지 않은 티켓. 어느 서버(BeginAuthSession)나 확인할 수 있다.
                    var identity = new SteamNetworkingIdentity();
                    identity.Clear();
                    ticket = SteamUser.GetAuthSessionTicket(buffer, buffer.Length, out length, ref identity);
                },
                data => data.m_hAuthTicket == ticket,
                data => data.m_eResult,
                Timeout,
                () => null);

            if (ticket == HAuthTicket.Invalid)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.Sdk, "GetAuthSessionTicket returned an invalid handle.", ProviderId, "STEAM_TICKET");
            }

            _ticket = ticket;

            if (result == null)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.Network, $"No auth ticket response in {Timeout:0.#}s.", ProviderId, "STEAM_TICKET_TIMEOUT");
            }

            if (result != EResult.k_EResultOK)
            {
                return Result<ProviderCredential>.Fail(ErrorKind.Sdk, $"Auth ticket failed: {result}.", ProviderId, result.ToString());
            }

            var steamId = SteamUser.GetSteamID().m_SteamID.ToString();
            var token = ToHex(buffer, (int)length);
            return Result<ProviderCredential>.Ok(new ProviderCredential(steamId, token, false, SteamFriends.GetPersonaName()));
        }

        private void CancelTicket()
        {
            if (_ticket == HAuthTicket.Invalid || !SteamworksVendor.IsInitialized) return;
            SteamUser.CancelAuthTicket(_ticket);
            _ticket = HAuthTicket.Invalid;
        }

        internal static string ToHex(byte[] bytes, int length)
        {
            var text = new StringBuilder(length * 2);
            for (var i = 0; i < length; i++) text.Append(bytes[i].ToString("x2"));
            return text.ToString();
        }

        internal static byte[] FromHex(string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length % 2 != 0) return null;
            var bytes = new byte[hex.Length / 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                if (!byte.TryParse(hex.Substring(i * 2, 2), System.Globalization.NumberStyles.HexNumber, null, out bytes[i])) return null;
            }

            return bytes;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AuthCategory.Id, Id, context => new SteamAuthProvider(context));
        }
    }
}
