using System;
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Analytics.Fake;
using Frenil.PlatformServices.Auth;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>분석 엣지케이스 하나. 적용하면 서비스를 다시 만들고 초기화 전에 가짜 제공사 둘(fake, fake-b)을 설정한다.</summary>
    public sealed class AnalyticsEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;

        /// <summary>적용 전에 저장할 수집 동의. null이면 지금 저장된 값을 그대로 쓴다.</summary>
        public ConsentState? Consent = ConsentState.Granted;

        /// <summary>Firebase 이름 규칙에 걸리는 이벤트를 스키마에 넣는다.</summary>
        public bool BadName;

        /// <summary>fake, fake-b 순서.</summary>
        public Action<FakeAnalyticsProvider, FakeAnalyticsProvider> Apply;
    }

    /// <summary>샘플 씬의 분석 엣지케이스 시나리오 (SPEC 6.2, 7.2). 모두 가짜 제공사로 흉내 낸다.</summary>
    public static class AnalyticsEdgeCaseScenarios
    {
        public static readonly IReadOnlyList<AnalyticsEdgeCaseScenario> All = new[]
        {
            new AnalyticsEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상 (동의함)",
                Steps = "적용 → '정상 이벤트'",
                Expected = "fake, fake-b, local-log 모두 Sent. local-log 파일에 한 줄 추가",
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "동의", Title = "동의 전 (첫 실행)", Consent = ConsentState.Unknown,
                Steps = "적용 → '정상 이벤트' → '동의함' → '정상 이벤트'",
                Expected = "첫 이벤트는 버림(버린 수 +1, 어디에도 안 감). 동의 뒤 이벤트만 전송. 버린 이벤트를 나중에 보내지 않음",
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "동의", Title = "거절 후 재시작", Consent = ConsentState.Denied,
                Steps = "적용 → '정상 이벤트' → '앱 재시작 흉내' → '정상 이벤트'",
                Expected = "재시작해도 거절 유지(저장됨). 두 번 모두 버림. SDK 자체 수집 꺼짐",
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "실패", Title = "fake-b 전송 실패",
                Steps = "적용 → '정상 이벤트'",
                Expected = "fake, local-log Sent. fake-b만 Failed(FAKE_SEND)",
                Apply = (_, b) => b.FailSend = true,
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "실패", Title = "fake-b 응답 없음 (5초 제한)",
                Steps = "적용 → '정상 이벤트' → 5초 기다림",
                Expected = "fake는 바로 받음. 5초 뒤 fake-b만 Failed(Network, 제한 시간)",
                Apply = (_, b) => b.HangSend = true,
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "지연", Title = "fake-b 2초 지연",
                Steps = "적용 → '정상 이벤트'",
                Expected = "fake는 바로 받고, 결과는 2초 뒤 셋 모두 Sent(늦은 제공사가 다른 제공사를 막지 않음)",
                Apply = (_, b) => b.SendDelaySeconds = 2f,
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "초기화", Title = "fake 초기화 실패",
                Steps = "적용 → '정상 이벤트'",
                Expected = "제공사 목록에서 fake가 빠짐(fake-b, local-log). 서비스는 Ready",
                Apply = (a, _) => a.FailInitialize = true,
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "초기화", Title = "fake, fake-b 모두 초기화 실패",
                Steps = "적용 → '정상 이벤트'",
                Expected = "local-log만 남아 계속 기록. local-log도 없으면 서비스 Failed",
                Apply = (a, b) => { a.FailInitialize = true; b.FailInitialize = true; },
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "매핑", Title = "fake-b에 stage_cleared 매핑 없음",
                Steps = "적용 → '정상 이벤트' 2번 → '매핑 검사'",
                Expected = "fake-b는 SkippedNoMapping, 경고는 한 번만. 매핑 검사에 fake-b MissingMapping",
                Apply = (_, b) => b.Unmap(SampleAnalytics.StageCleared),
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "이름", Title = "Firebase 이름 규칙 위반", BadName = true,
                Steps = "적용 → '매핑 검사'",
                Expected = "fake(Firebase 규칙)에 debug-tap InvalidName. 나머지 제공사는 문제 없음",
                Apply = (a, _) => a.UseFirebaseNameRule = true,
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "스키마", Title = "스키마에 없는 이벤트, 타입 틀림",
                Steps = "적용 → '없는 이벤트' → '타입 틀림'",
                Expected = "둘 다 Rejected, 어떤 제공사로도 안 감. 콘솔에 오류 로그(개발 빌드)",
            },
            new AnalyticsEdgeCaseScenario
            {
                Code = "공통", Title = "로그인·광고·구매 결과 기록",
                Steps = "적용 → 계정 창에서 '로그인 (창)', 광고 창에서 보상 광고, 결제 창에서 구매",
                Expected = "login, ad_reward_granted, purchase_completed가 모든 제공사에 기록. 적용 때 자동 로그인의 login도 기록(초기화 순서와 무관)",
            },
        };

        /// <summary>
        /// 시나리오를 적용한다. 서비스를 다시 만들고 초기화 전에 가짜 제공사를 설정한다(= 앱 재시작).
        /// 동의 상태는 디스크에 저장해 실제 재시작처럼 읽게 한다.
        /// </summary>
        public static async Awaitable<string> ApplyAsync(AnalyticsEdgeCaseScenario scenario, Action onBuilt = null)
        {
            if (scenario.Consent.HasValue) SampleBackend.AnalyticsConsent.Save(ConsentGate.Serialize(scenario.Consent.Value));
            PlatformAnalytics.Configure(SampleAnalytics.CreateSchema(scenario.BadName), SampleBackend.AnalyticsConsent);
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);

            var beforeA = FakeAnalyticsProvider.Latest("fake");
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            var a = FakeAnalyticsProvider.Latest("fake");
            var b = FakeAnalyticsProvider.Latest("fake-b");
            onBuilt?.Invoke();
            if (a == null || b == null || ReferenceEquals(a, beforeA))
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId();
                return "<color=#ffb74d>분석 제공사에 fake, fake-b가 없어 시나리오를 적용할 수 없습니다.</color> 설정 창에서 분석에 fake, fake-b를 적용하세요.";
            }

            a.ResetScenario();
            b.ResetScenario();
            scenario.Apply?.Invoke(a, b);

            var init = await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            return init.IsSuccess ? string.Empty : $"초기화: {init.Error}";
        }

        /// <summary>앱 재시작 흉내. 가짜 제공사 설정은 끄고(새로 켜진 앱) 저장된 동의를 다시 읽는다.</summary>
        public static async Awaitable SimulateRestartAsync(Action onBuilt = null)
        {
            PlatformAnalytics.Configure(PlatformAnalytics.Schema ?? SampleAnalytics.CreateSchema(), SampleBackend.AnalyticsConsent);
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            FakeAnalyticsProvider.Latest("fake")?.ResetScenario();
            onBuilt?.Invoke();
            FakeAnalyticsProvider.Latest("fake-b")?.ResetScenario();
            await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
        }
    }
}
