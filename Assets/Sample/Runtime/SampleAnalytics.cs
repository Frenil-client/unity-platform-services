using System.Collections.Generic;
using Frenil.PlatformServices.Analytics;

namespace PlatformServicesSample
{
    /// <summary>
    /// 테스트 씬의 분석 이벤트 정의. 패키지 공통 이벤트(로그인, 광고 보상, 구매)와 테스트 창 버튼이 보내는 이벤트.
    /// 실제 게임은 AnalyticsSchemaAsset으로 같은 내용을 에셋에 둔다(로비 게임).
    /// </summary>
    public static class SampleAnalytics
    {
        public const string StageCleared = "stage_cleared";

        /// <summary>Firebase 이름 규칙에 걸리는 이름(하이픈). 이름 규칙 시나리오만 스키마에 넣는다.</summary>
        public const string BadName = "debug-tap";

        public static AnalyticsSchema CreateSchema(bool includeBadName = false)
        {
            var schema = new AnalyticsSchema()
                .AddPlatformEvents()
                .Define(StageCleared,
                    new ParamDefinition("stage", ParamType.Int, true),
                    new ParamDefinition("time", ParamType.Float),
                    new ParamDefinition("first", ParamType.Bool));
            if (includeBadName) schema.Define(BadName);
            return schema;
        }

        public static Dictionary<string, object> StageParams(int stage) => new Dictionary<string, object>
        {
            { "stage", stage }, { "time", 12.5f + stage }, { "first", stage == 1 },
        };
    }
}
