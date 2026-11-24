// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_AUTH
using System;
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Auth.Fake;
using Frenil.PlatformServices.Testing.Auth;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>계정 시나리오를 적용할 때 넘기는 값.</summary>
    public sealed class AuthScenarioContext
    {
        public FakeAuthProvider Sdk;
        public FakeAuthBackend Server;

        /// <summary>적용 직전의 게임 사용자 ID (정지 시나리오가 쓴다).</summary>
        public string PreviousPlayerId;
    }

    /// <summary>계정 엣지케이스 하나. 적용하면 서비스를 다시 만들고 초기화한다(= 앱 재시작). 자동 로그인 결과가 바로 나온다.</summary>
    public sealed class AuthEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;

        /// <summary>저장된 세션을 지운다(첫 실행 흉내).</summary>
        public bool ClearSession;

        /// <summary>SDK 로그인도 지운다(SDK에 로그인한 적 없음).</summary>
        public bool ClearSdkAccount;

        public Action<AuthScenarioContext> Apply;
    }

    /// <summary>샘플 씬의 계정 엣지케이스 시나리오 (SPEC 6.1). 모두 가짜 SDK와 가짜 서버로 흉내 낸다.</summary>
    public static class AuthEdgeCaseScenarios
    {
        public static readonly IReadOnlyList<AuthEdgeCaseScenario> All = new[]
        {
            new AuthEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상 (재시작 자동 로그인)",
                Steps = "적용(= 앱 재시작)",
                Expected = "창 없이 자동 로그인, 같은 게임 사용자 ID. 서버 사용자 수 그대로",
            },
            new AuthEdgeCaseScenario
            {
                Code = "첫 실행", Title = "처음 실행 (익명 로그인)", ClearSession = true, ClearSdkAccount = true,
                Steps = "적용",
                Expected = "익명 사용자를 만들고 새 게임 사용자 ID 발급(새 사용자: 예)",
            },
            new AuthEdgeCaseScenario
            {
                Code = "창", Title = "창이 필요한 SDK (익명 없음)", ClearSession = true, ClearSdkAccount = true,
                Steps = "적용 → '로그인 (창)'",
                Expected = "자동 로그인은 건너뛰고 로그아웃 상태(창을 띄우지 않음). 로그인 버튼으로 창을 열면 로그인",
                Apply = c => c.Sdk.RequireInteraction = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "창", Title = "로그인 창을 닫음 (취소)",
                Steps = "'로그아웃' → '로그인 (창)'",
                Expected = "Cancelled, 안내 없음. 서버 검증 요청 없음",
                Apply = c => c.Sdk.CancelSignIn = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "SDK", Title = "SDK 로그인 실패",
                Steps = "'로그아웃' → '로그인 (창)'",
                Expected = "Sdk 오류(FAKE_SIGN_IN), 제공사 ID fake",
                Apply = c => c.Sdk.FailSignIn = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "서버", Title = "토큰 만료 1회",
                Steps = "적용",
                Expected = "서버가 TOKEN_EXPIRED → 새 토큰으로 한 번 더 → 로그인. 서버 검증 요청 2회",
                Apply = c => c.Sdk.ExpiredTokenCount = 1,
            },
            new AuthEdgeCaseScenario
            {
                Code = "서버", Title = "서버 응답 유실 1회",
                Steps = "적용 → 약 10초 기다림",
                Expected = "제한 시간 뒤 다시 보내 로그인. 서버 사용자 수 그대로(사용자 중복 없음)",
                Apply = c => c.Server.LoseResponseCount = 1,
            },
            new AuthEdgeCaseScenario
            {
                Code = "오프라인", Title = "오프라인 시작 (저장 세션 있음)",
                Steps = "적용 → '서버 다시 연결' → '창 없이 로그인'",
                Expected = "지난 세션으로 오프라인 이어 쓰기(같은 사용자 ID, 오프라인 표시). 서버가 돌아오면 서버 확인으로 바뀜",
                Apply = c => c.Server.Offline = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "오프라인", Title = "오프라인 첫 실행 (저장 세션 없음)", ClearSession = true,
                Steps = "적용",
                Expected = "Network, 로그아웃 상태, 사용자 ID 없음(이어 쓸 세션이 없음)",
                Apply = c => c.Server.Offline = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "서버", Title = "위조 토큰으로 거절",
                Steps = "적용",
                Expected = "Backend(INVALID_TOKEN). 로그인과 저장 세션 삭제, 사용자 ID 없음",
                Apply = c => c.Server.RejectTokens = true,
            },
            new AuthEdgeCaseScenario
            {
                Code = "서버", Title = "정지된 계정",
                Steps = "적용 (지금 SDK 계정에 묶인 사용자를 서버에서 정지)",
                Expected = "Backend(BANNED). 로그인과 저장 세션 삭제. 오프라인 이어 쓰기에도 쓰지 않음",
                Apply = c =>
                {
                    // 직전 시나리오에서 로그아웃 상태였을 수 있어, 게임 사용자 ID 대신 SDK 계정으로 정지 대상을 찾는다.
                    var target = c.Server.PlayerOf(FakeAuthProvider.Id, FakeAuthAccount.CurrentUserId) ?? c.PreviousPlayerId;
                    if (target != null) c.Server.Ban(target);
                },
            },
            new AuthEdgeCaseScenario
            {
                Code = "계정", Title = "SDK 계정이 바뀜 (다른 Steam 계정 등)",
                Steps = "적용",
                Expected = "지난 세션을 쓰지 않고 새로 확인. 다른 게임 사용자 ID(새 사용자: 예)",
                Apply = _ => FakeAuthProvider.SwitchAccount("other-" + Guid.NewGuid().ToString("N").Substring(0, 6)),
            },
            new AuthEdgeCaseScenario
            {
                Code = "순서", Title = "로그인 중 로그아웃 (창 3초)",
                Steps = "'로그아웃' → '로그인 (창)' → 3초 안에 '로그아웃'",
                Expected = "늦게 온 결과는 버리고 Cancelled. 로그아웃 상태, 서버 검증 요청 없음",
                Apply = c => c.Sdk.SignInDelaySeconds = 3f,
            },
            new AuthEdgeCaseScenario
            {
                Code = "입력", Title = "로그인 연타 (창 3초)",
                Steps = "'로그아웃' → '로그인 2번 연속'",
                Expected = "두 번째 요청 NotReady(in progress). 로그인은 한 번",
                Apply = c => c.Sdk.SignInDelaySeconds = 3f,
            },
            new AuthEdgeCaseScenario
            {
                Code = "로그아웃", Title = "직접 로그아웃 뒤 재시작",
                Steps = "'로그아웃' → '앱 재시작 흉내' → '로그인 (창)' → '앱 재시작 흉내'",
                Expected = "로그아웃 뒤 재시작은 자동 로그인 안 함. 다시 로그인하면 다음 재시작부터 자동 로그인",
            },
        };

        /// <summary>
        /// 시나리오를 적용한다. 서비스를 다시 만들고 초기화 전에 가짜 SDK를 설정한다(= 앱 재시작).
        /// 가짜 서버의 사용자 기록은 지우지 않는다(서버는 살아 있다).
        /// </summary>
        public static async Awaitable<string> ApplyAsync(AuthEdgeCaseScenario scenario)
        {
            var server = SampleBackend.Auth;
            var previous = PlatformServices.Player.PlayerId;
            server.ResetScenario();

            // 직접 로그아웃 표시가 남아 있으면 자동 로그인을 하지 않으므로, 시나리오 시작 전에는 지운다.
            if (scenario.ClearSession || AuthSession.Deserialize(SampleBackend.AuthSessions.Load()) == null)
            {
                SampleBackend.AuthSessions.Save(string.Empty);
            }

            if (scenario.ClearSdkAccount) FakeAuthProvider.SwitchAccount(null);

            PlatformAuth.Configure(server, SampleBackend.AuthSessions);
            PlatformServices.Player.SetPlayerId(null);

            var before = FakeAuthProvider.Latest;
            PlatformServices.Build();
            var sdk = FakeAuthProvider.Latest;
            if (sdk == null || ReferenceEquals(sdk, before))
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId();
                return "<color=#ffb74d>계정 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 설정 창에서 계정에 fake를 적용하세요.";
            }

            sdk.ResetScenario();
            scenario.Apply?.Invoke(new AuthScenarioContext { Sdk = sdk, Server = server, PreviousPlayerId = previous });

            var init = await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            return init.IsSuccess ? string.Empty : $"초기화: {init.Error}";
        }

        /// <summary>
        /// 앱 재시작 흉내. 서비스를 다시 만들어 저장된 세션을 다시 읽고 자동 로그인한다.
        /// 가짜 서버 상태(오프라인, 정지)와 가짜 SDK 로그인은 그대로 둔다. 가짜 SDK의 실패 설정은 끈다(새로 켜진 앱).
        /// </summary>
        public static async Awaitable SimulateRestartAsync()
        {
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            FakeAuthProvider.Latest?.ResetScenario();
            await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
        }
    }
}
#endif
