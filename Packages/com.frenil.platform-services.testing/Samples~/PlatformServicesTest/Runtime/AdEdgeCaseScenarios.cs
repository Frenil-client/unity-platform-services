// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_ADS
using System;
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Ads.Fake;
using Frenil.PlatformServices.Testing.Ads;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>시나리오가 바꿀 수 있는 대상. 1순위, 2순위는 현재 프로필의 광고 제공사 순서다.</summary>
    public sealed class AdScenarioContext
    {
        public FakeAdProvider First;
        public FakeAdProvider Second;
        public FakeAdRewardBackend Server;
    }

    /// <summary>엣지케이스 하나. 적용하면 fake 제공사, 가짜 서버, 시간 값이 그 상황이 된다.</summary>
    public sealed class AdEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;
        public bool NeedsSecondProvider;
        public float LoadTimeoutSeconds = 30f;
        public float RewardGraceSeconds = 0.5f;
        public float CloseTimeoutSeconds = 300f;
        public bool ClearPlayerId;
        public Action<AdScenarioContext> Apply;
    }

    /// <summary>
    /// 샘플 씬의 광고 엣지케이스 시나리오 (SPEC 6.3). 모두 모의 실패다. 실제 SDK에서 확인한 것과 구분해서 본다.
    /// </summary>
    public static class AdEdgeCaseScenarios
    {
        public static readonly IReadOnlyList<AdEdgeCaseScenario> All = new[]
        {
            new AdEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상",
                Steps = "불러오기 → 보상형 표시",
                Expected = "1순위가 표시, 끝까지 시청, 보상 지급됨",
            },
            new AdEdgeCaseScenario
            {
                Code = "초기화", Title = "1순위 초기화 실패", NeedsSecondProvider = true,
                Steps = "불러오기 → 보상형 표시",
                Expected = "제공사 목록에서 1순위가 빠지고 2순위만 남음. 2순위가 표시",
                Apply = c => c.First.FailInitialize = true,
            },
            new AdEdgeCaseScenario
            {
                Code = "불러오기", Title = "1순위 불러오기 실패", NeedsSecondProvider = true,
                Steps = "불러오기 → 보상형 표시",
                Expected = "불러오기 성공(2순위 준비). 표시는 2순위, 시도 순서에 2순위만",
                Apply = c => c.First.FailLoad = true,
            },
            new AdEdgeCaseScenario
            {
                Code = "불러오기", Title = "1순위 불러오기 콜백 누락 (시간 제한 3초)", LoadTimeoutSeconds = 3f,
                Steps = "불러오기 → 기다림 → 보상형 표시",
                Expected = "불러오기가 약 3초 뒤 끝남. 1순위는 Network(timed out), 2순위가 있으면 2순위가 표시",
                Apply = c => c.First.LoadNeverCompletes = true,
            },
            new AdEdgeCaseScenario
            {
                Code = "표시", Title = "1순위 표시 실패 → 같은 요청에서 2순위", NeedsSecondProvider = true,
                Steps = "불러오기 → 보상형 표시",
                Expected = "표시한 제공사 2순위, 시도 순서 1순위 > 2순위",
                Apply = c => c.First.FailShow = true,
            },
            new AdEdgeCaseScenario
            {
                Code = "표시", Title = "중간에 닫음",
                Steps = "불러오기 → 보상형 표시",
                Expected = "결과 '중간에 닫음', 보상 요청 안 함, 2순위로 넘기지 않음",
                Apply = c => c.First.ShowOutcome = AdShowOutcome.Closed,
            },
            new AdEdgeCaseScenario
            {
                Code = "표시", Title = "표시 중 다시 표시 (광고 3초)",
                Steps = "불러오기 → '표시 2번 연속'",
                Expected = "두 번째 요청은 NotReady(being shown). 광고는 하나만, 보상도 한 번",
                Apply = c => c.First.ShowDurationSeconds = 3f,
            },
            new AdEdgeCaseScenario
            {
                Code = "만료", Title = "불러온 광고 만료",
                Steps = "불러오기 → '광고 만료' → 보상형 표시 → 보상형 표시",
                Expected = "첫 표시는 만료된 광고를 건너뜀(2순위 표시 또는 NotReady). 그 사이 다시 불러와 두 번째 표시는 성공",
            },
            new AdEdgeCaseScenario
            {
                Code = "콜백", Title = "보상 콜백이 닫힘 0.3초 뒤 (허용 0.5초 안)",
                Steps = "불러오기 → 보상형 표시",
                Expected = "끝까지 시청으로 처리, 보상 지급됨",
                Apply = c =>
                {
                    c.First.ShowDurationSeconds = 1f;
                    c.First.RewardAfterCloseSeconds = 0.3f;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "콜백", Title = "보상 콜백이 닫힘 1.5초 뒤 (허용 밖, 알려진 한계)",
                Steps = "불러오기 → 보상형 표시",
                Expected = "'중간에 닫음'으로 처리, 보상 없음. 허용 시간 값으로 조정한다",
                Apply = c =>
                {
                    c.First.ShowDurationSeconds = 1f;
                    c.First.RewardAfterCloseSeconds = 1.5f;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "콜백", Title = "닫힘 콜백 누락, 보상은 받음 (감시 5초)", CloseTimeoutSeconds = 5f,
                Steps = "불러오기 → 보상형 표시 → 5초 기다림",
                Expected = "약 6초 뒤 끝까지 시청으로 처리, 보상 지급됨. 콘솔에 close callback 경고",
                Apply = c =>
                {
                    c.First.ShowDurationSeconds = 1f;
                    c.First.CloseNeverArrives = true;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "콜백", Title = "닫힘 콜백 누락, 보상 없음 (감시 5초)", CloseTimeoutSeconds = 5f,
                Steps = "불러오기 → 보상형 표시 → 5초 기다림",
                Expected = "약 6초 뒤 Sdk 오류 CLOSE_TIMEOUT",
                Apply = c =>
                {
                    c.First.ShowDurationSeconds = 1f;
                    c.First.CloseNeverArrives = true;
                    c.First.ShowOutcome = AdShowOutcome.Closed;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "스레드", Title = "SDK 콜백이 다른 스레드에서 옴",
                Steps = "불러오기 → 보상형 표시",
                Expected = "정상 처리(메인 스레드로 넘김). 끝까지 시청, 보상 지급됨",
                Apply = c =>
                {
                    c.First.ShowDurationSeconds = 0.5f;
                    c.First.CallbacksFromBackgroundThread = true;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "시청 ID", Title = "SDK 시청 값이 매번 같음 (AdMob 에디터처럼)",
                Steps = "불러오기 → 보상형 표시 → 보상형 표시",
                Expected = "시청 ID 앞부분은 같고 끝 고유값이 다름. 두 번 모두 지급됨(중복으로 막히지 않음)",
                Apply = c => c.First.FixedSdkToken = "Placeholder Response ID",
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "지급 응답 유실 1회",
                Steps = "불러오기 → 보상형 표시 → 약 10초 기다림",
                Expected = "재시도에서 '이미 지급됨'. 서버 지급 수는 1만 늘어남",
                Apply = c => c.Server.LoseResponseCount = 1,
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "서버에 닿지 않음 3회 → 확인 중",
                Steps = "불러오기 → 보상형 표시 → '대기 보상 재요청'",
                Expected = "표시 뒤 '확인 중'(대기 1건). 재요청하면 지급됨, 대기 0건",
                Apply = c => c.Server.FailBeforeProcessCount = 3,
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "확인 중에 앱 재시작",
                Steps = "불러오기 → 보상형 표시 → '앱 재시작 흉내'",
                Expected = "재시작 뒤 디스크 대기열에서 다시 요청해 지급됨. 서버 지급 수는 1만 늘어남",
                Apply = c => c.Server.FailBeforeProcessCount = 3,
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "일일 한도 1회",
                Steps = "불러오기 → 보상형 표시 → 보상형 표시",
                Expected = "첫 표시는 지급, 두 번째는 서버 거절 DAILY_LIMIT. 대기열에 남지 않음",
                Apply = c =>
                {
                    c.Server.ResetServerState();
                    c.Server.DailyLimitPerPlayer = 1;
                },
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "서버가 모두 거절",
                Steps = "불러오기 → 보상형 표시",
                Expected = "서버 거절 REJECTED, 재시도 안 함",
                Apply = c => c.Server.RejectAll = true,
            },
            new AdEdgeCaseScenario
            {
                Code = "지급", Title = "사용자 ID 없음", ClearPlayerId = true,
                Steps = "불러오기 → 보상형 표시",
                Expected = "광고는 표시되지만 보상 요청은 NotReady(No player id). 서버에 보내지 않음",
            },
        };

        /// <summary>
        /// 시나리오를 적용한다. 서비스를 다시 만들고, 초기화 전에 fake 제공사를 설정해 초기화 실패도 재현한다.
        /// 돌려주는 값은 적용 결과 안내 문장.
        /// </summary>
        public static async Awaitable<string> ApplyAsync(AdEdgeCaseScenario scenario)
        {
            RealSdkCrossCheck.ClearAll();
            AdsModule.LoadTimeoutSeconds = scenario.LoadTimeoutSeconds;
            RewardedShowTracker.RewardGraceSeconds = scenario.RewardGraceSeconds;
            RewardedShowTracker.CloseTimeoutSeconds = scenario.CloseTimeoutSeconds;

            var server = SampleBackend.AdRewards;
            server.ResetScenario();

            PlatformServices.Build();

            // 서비스의 ActiveProviders는 초기화 뒤에 채워지므로, 1·2순위는 프로필의 광고 제공사 순서에서 읽는다.
            // Build가 방금 만든 fake 인스턴스가 Latest로 잡힌다.
            var ids = new List<string>();
            if (PlatformServices.ActiveProfile != null)
            {
                foreach (var entry in PlatformServices.ActiveProfile.GetProviders(AdsCategory.Id))
                {
                    if (entry != null && !ids.Contains(entry.ProviderId)) ids.Add(entry.ProviderId);
                }
            }

            var context = new AdScenarioContext
            {
                First = ids.Count > 0 ? FakeAdProvider.Latest(ids[0]) : null,
                Second = ids.Count > 1 ? FakeAdProvider.Latest(ids[1]) : null,
                Server = server,
            };

            if (context.First == null)
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId(scenario.ClearPlayerId);
                return "<color=#ffb74d>1순위 광고 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 설정 창에서 fake-a, fake를 적용하세요.";
            }

            context.First.ResetScenario();
            context.Second?.ResetScenario();
            scenario.Apply?.Invoke(context);

            var init = await PlatformServices.InitializeAsync();
            // 계정 서비스가 초기화 때 로그인 결과로 사용자 ID를 채운다. 그 뒤에 시나리오의 사용자 ID 설정을 적용한다.
            SampleBackend.ApplyPlayerId(scenario.ClearPlayerId);
            var note = scenario.NeedsSecondProvider && context.Second == null
                ? "\n<color=#ffb74d>2순위 fake 제공사가 없어 기대 결과와 다를 수 있습니다.</color>"
                : string.Empty;
            return (init.IsSuccess ? string.Empty : $"초기화: {init.Error}\n") + note;
        }

        /// <summary>
        /// 앱 재시작 흉내. 보상 요청기를 새로 만들어 디스크 대기열을 다시 읽고, 서비스를 다시 만든 뒤 남은 보상을 보낸다.
        /// 가짜 서버의 지급 기록은 그대로 둔다(서버는 살아 있다).
        /// </summary>
        public static async Awaitable<int> SimulateRestartAsync()
        {
            RealSdkCrossCheck.ClearAll();
            SampleBackend.AdRewards.ResetScenario();
            // 연결하면 대기 보상은 로그인할 때(이미 로그인했으면 다음 프레임에) 스스로 다시 보낸다.
            var rewards = PlatformAds.ConfigureRewards(SampleBackend.AdRewards);
            var granted = 0;
            rewards.Granted += grant =>
            {
                granted++;
                SampleLog.Info($"대기 중이던 광고 보상 지급 확인: {grant.Amount} ({grant.WatchId})");
            };
            SampleLog.Info($"앱 재시작 흉내: 디스크 대기열 {rewards.Pending.Count}건");

            PlatformServices.Build();
            await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            // 자동 재전송이 아직 돌고 있으면 끝날 때까지 기다리고, 끝났으면 남은 것만 한 번 더 확인한다.
            await rewards.ProcessPendingAsync();
            return granted;
        }
    }
}
#endif
