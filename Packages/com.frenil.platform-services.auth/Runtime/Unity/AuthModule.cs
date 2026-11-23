using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Auth
{
    /// <summary>계정 카테고리를 공통 패키지에 알린다. 플랫폼 계정에 묶이므로 단일 제공사이고, 다른 서비스보다 먼저 초기화한다.</summary>
    public sealed class AuthModule : ICategoryModule
    {
        public string CategoryId => AuthCategory.Id;

        public Type ServiceType => typeof(IAuthService);

        public CompositionMode Mode => CompositionMode.Single;

        public InitPhase Phase => InitPhase.Auth;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            if (!(providers[0] is AuthProviderBase provider))
            {
                throw new InvalidOperationException($"Provider '{providers[0].ProviderId}' is not a {nameof(AuthProviderBase)}.");
            }

            return new AuthService(provider);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedAuthService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new AuthModule());
    }

    /// <summary>계정 단축 진입점과 서버 연결.</summary>
    public static class PlatformAuth
    {
        public static IAuthService Service => PlatformServices.Get<IAuthService>();

        /// <summary>게임 서버의 로그인 검증 API. Configure 전이면 null이고, 로그인은 NotSupported로 실패한다.</summary>
        public static IAuthBackend Backend { get; private set; }

        /// <summary>마지막 세션 저장소. 비우면 persistentDataPath의 파일.</summary>
        public static IAuthSessionStore Store { get; private set; }

        /// <summary>초기화 때 창 없는 로그인을 한 번 시도한다. 사용자가 직접 로그아웃했으면 하지 않는다. 기본 true.</summary>
        public static bool AutoSignIn { get; private set; } = true;

        /// <summary>서비스 초기화 전에 부른다.</summary>
        public static void Configure(IAuthBackend backend, IAuthSessionStore store = null, bool autoSignIn = true)
        {
            Backend = backend;
            Store = store;
            AutoSignIn = autoSignIn;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Backend = null;
            Store = null;
            AutoSignIn = true;
        }
    }
}
