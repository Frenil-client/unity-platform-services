using System;
using UnityEngine;

namespace Frenil.PlatformServices.Auth
{
    /// <summary>
    /// 계정 서비스 (SPEC 6.1). SDK 로그인 → 서버 검증 → 게임 사용자 ID → PlatformServices.Player.
    /// 플랫폼 계정에 묶이므로 단일 제공사다.
    /// </summary>
    public interface IAuthService : IPlatformService
    {
        AuthState AuthState { get; }

        /// <summary>로그인하지 않았으면 null.</summary>
        AuthUser CurrentUser { get; }

        /// <summary>
        /// 마지막 로그인 실패 사유(자동 로그인 포함). 성공하면 null. 앱 시작 때 정지 계정(BANNED) 안내처럼
        /// 자동 로그인이 왜 안 됐는지 게임이 알아야 할 때 읽는다.
        /// </summary>
        ServiceError LastSignInError { get; }

        /// <summary>로그인, 로그아웃, 계정 바뀜, 오프라인에서 서버 확인으로 바뀜. 로그아웃이면 null.</summary>
        event Action<AuthUser> UserChanged;

        /// <summary>
        /// 로그인. interactive가 false면 창 없이 시도한다(초기화 때 자동으로 한 번 한다).
        /// 이미 서버 확인까지 끝난 사용자가 있으면 그 사용자를 돌려준다. 오프라인 사용자면 서버 확인을 다시 시도한다.
        /// </summary>
        Awaitable<Result<AuthUser>> SignInAsync(bool interactive = true);

        /// <summary>로그아웃. 진행 중인 로그인은 Cancelled로 끝난다. 다음 실행에서 자동 로그인하지 않는다.</summary>
        Awaitable<Result> SignOutAsync();

        /// <summary>게임 서버가 다시 검증할 제공사 토큰 (서버 API를 직접 부를 때).</summary>
        Awaitable<Result<string>> GetProviderTokenAsync(bool forceRefresh = false);
    }
}
