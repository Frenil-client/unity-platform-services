using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>
    /// 게임의 이벤트 정의 에셋 (SPEC 5.6 AnalyticsSchema). 이벤트 이름과 파라미터를 한곳에 둔다.
    /// 광고·결제·계정 패키지가 내보내는 공통 이벤트는 includePlatformEvents로 함께 넣는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Analytics/Analytics Schema", fileName = "AnalyticsSchema")]
    public sealed class AnalyticsSchemaAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Param
        {
            public string Name = "value";
            public ParamType Type = ParamType.String;
            public bool Required;
        }

        [Serializable]
        public sealed class Event
        {
            public string Name = "stage_cleared";
            public List<Param> Params = new List<Param>();
        }

        [Tooltip("광고 보상, 구매, 로그인처럼 패키지가 공통 이벤트 통로로 내보내는 이벤트를 함께 넣는다.")]
        [SerializeField] private bool includePlatformEvents = true;

        [SerializeField] private List<Event> events = new List<Event>();

        public bool IncludePlatformEvents => includePlatformEvents;

        public IReadOnlyList<Event> Events => events;

        public AnalyticsSchema ToSchema()
        {
            var schema = new AnalyticsSchema();
            if (includePlatformEvents) schema.AddPlatformEvents();

            foreach (var e in events)
            {
                if (e == null || string.IsNullOrWhiteSpace(e.Name)) continue;
                var parameters = new List<ParamDefinition>();
                foreach (var p in e.Params)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;
                    parameters.Add(new ParamDefinition(p.Name.Trim(), p.Type, p.Required));
                }

                schema.Define(e.Name.Trim(), parameters.ToArray());
            }

            return schema;
        }
    }
}
