// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_CONTENT
using System;
using System.Collections.Generic;
using System.Linq;
using Frenil.PlatformServices.Content;
using Frenil.PlatformServices.Content.Fake;

namespace PlatformServicesSample
{
    public sealed class ContentEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;
        public Action Apply;
    }

    /// <summary>
    /// 리소스 엣지케이스. fake 제공사의 시나리오(FakeContent)를 바꾼다. 상태가 정적이라 서비스를 다시 만들 필요가 없다.
    /// 받은 양은 시나리오를 바꿔도 남는다(끊긴 뒤 이어 받기를 보려고). "첫 실행"이 붙은 시나리오만 지운다.
    /// </summary>
    public static class ContentEdgeCaseScenarios
    {
        public const string SampleBootLabel = "sample_boot";
        public const string ChapterLabel = "sample_chapter";
        public const string SampleAddress = "sample/greeting";

        public static string BootLabel => string.IsNullOrEmpty(PlatformContent.BootLabel) ? SampleBootLabel : PlatformContent.BootLabel;

        public static bool IsFake => PlatformContent.Service.ActiveProviders.Contains(FakeContentProvider.Id);

        public static readonly IReadOnlyList<ContentEdgeCaseScenario> All = new[]
        {
            new ContentEdgeCaseScenario
            {
                Code = "확인", Title = "최신 (받을 것 없음)",
                Steps = "카탈로그 확인",
                Expected = "확인 성공, 카탈로그 갱신 없음, 받을 크기 0KB",
                Apply = () => FakeContent.Mode = FakeContentMode.UpToDate,
            },
            new ContentEdgeCaseScenario
            {
                Code = "확인", Title = "업데이트 있음 (첫 실행)",
                Steps = "카탈로그 확인 → 시작 라벨 받기",
                Expected = "확인: 카탈로그 갱신, 24.0MB. 받기: 진행률이 0에서 끝까지, 실행 기록에 content_downloaded. 다시 확인하면 0KB",
                Apply = () =>
                {
                    FakeContent.ResetScenario();
                    FakeContent.Mode = FakeContentMode.UpdateAvailable;
                },
            },
            new ContentEdgeCaseScenario
            {
                Code = "확인", Title = "오프라인, 받아 둔 리소스 있음",
                Steps = "카탈로그 확인",
                Expected = "확인 실패 Network (SIMULATED), '받아 둔 리소스로 시작: 가능'",
                Apply = () => FakeContent.Mode = FakeContentMode.OfflineWithCache,
            },
            new ContentEdgeCaseScenario
            {
                Code = "확인", Title = "오프라인, 첫 실행",
                Steps = "카탈로그 확인",
                Expected = "확인 실패 Network (SIMULATED), '받아 둔 리소스로 시작: 불가' → 게임은 재시도 안내",
                Apply = () =>
                {
                    FakeContent.ResetScenario();
                    FakeContent.Mode = FakeContentMode.OfflineFirstRun;
                },
            },
            new ContentEdgeCaseScenario
            {
                Code = "받기", Title = "다운로드 중 끊김 → 이어 받기",
                Steps = "시작 라벨 받기 → 끊기면 다시 시작 라벨 받기",
                Expected = "첫 받기가 절반쯤에서 Network (SIMULATED). 다시 받으면 받은 부분부터 이어서 끝까지, 이벤트는 끝났을 때 한 번",
                Apply = () =>
                {
                    FakeContent.ResetScenario();
                    FakeContent.Mode = FakeContentMode.UpdateAvailable;
                    FakeContent.FailDownloadOnce = true;
                },
            },
            new ContentEdgeCaseScenario
            {
                Code = "받기", Title = "들어갈 때 받는 콘텐츠 (챕터 라벨)",
                Steps = "챕터 라벨 받기",
                Expected = "8.0MB를 받고 content_downloaded(label sample_chapter). 시작 라벨과 따로 센다",
                Apply = () => FakeContent.Mode = FakeContentMode.UpdateAvailable,
            },
            new ContentEdgeCaseScenario
            {
                Code = "로드", Title = "로드 실패",
                Steps = "리소스 로드",
                Expected = "Sdk (SIMULATED). 보유 리소스 수는 그대로",
                Apply = () =>
                {
                    FakeContent.Mode = FakeContentMode.UpToDate;
                    FakeContent.FailLoads = true;
                },
            },
            new ContentEdgeCaseScenario
            {
                Code = "로드", Title = "로드 중 화면이 닫힘 (늦게 도착한 결과)",
                Steps = "로드 중 화면 닫기",
                Expected = "1.5초 뒤 결과가 도착하지만 화면 묶음이 이미 반환돼 바로 반환. 늦은 결과 반환 +1, 보유 리소스 수는 그대로",
                Apply = () =>
                {
                    FakeContent.Mode = FakeContentMode.UpToDate;
                    FakeContent.FailLoads = false;
                    FakeContent.LoadDelaySeconds = 1.5f;
                },
            },
            new ContentEdgeCaseScenario
            {
                Code = "통과", Title = "실제 Addressables로 되돌리기",
                Steps = "카탈로그 확인",
                Expected = "fake가 흉내를 멈추고 Addressables가 있으면 실제로 확인한다(없으면 최신)",
                Apply = () =>
                {
                    FakeContent.ResetScenario();
                    FakeContent.Mode = FakeContentMode.PassThrough;
                },
            },
        };
    }
}
#endif