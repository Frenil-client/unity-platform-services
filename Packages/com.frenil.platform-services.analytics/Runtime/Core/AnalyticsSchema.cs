using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices.Analytics
{
    public enum ParamType
    {
        String = 0,
        Int,
        Float,
        Bool,
    }

    public sealed class ParamDefinition
    {
        public ParamDefinition(string name, ParamType type, bool required = false)
        {
            Name = name;
            Type = type;
            Required = required;
        }

        public string Name { get; }

        public ParamType Type { get; }

        public bool Required { get; }
    }

    public sealed class EventDefinition
    {
        public EventDefinition(string name, IReadOnlyList<ParamDefinition> parameters)
        {
            Name = name;
            Parameters = parameters ?? Array.Empty<ParamDefinition>();
        }

        public string Name { get; }

        public IReadOnlyList<ParamDefinition> Parameters { get; }

        public ParamDefinition Find(string paramName)
        {
            foreach (var p in Parameters)
            {
                if (string.Equals(p.Name, paramName, StringComparison.Ordinal)) return p;
            }

            return null;
        }
    }

    public enum SchemaIssueKind
    {
        /// <summary>스키마에 없는 이벤트 이름.</summary>
        UnknownEvent = 0,

        /// <summary>필수 파라미터가 없다.</summary>
        MissingParam,

        /// <summary>파라미터 값의 타입이 정의와 다르다.</summary>
        WrongType,

        /// <summary>정의에 없는 파라미터.</summary>
        UnknownParam,

        /// <summary>제공사 매핑에 없는 이벤트(그 제공사로 보내지 않는다).</summary>
        MissingMapping,

        /// <summary>제공사 이름 규칙(길이, 문자, 예약어)에 맞지 않는 이름.</summary>
        InvalidName,
    }

    public readonly struct SchemaIssue
    {
        public SchemaIssue(SchemaIssueKind kind, string eventName, string detail)
        {
            Kind = kind;
            EventName = eventName;
            Detail = detail;
        }

        public SchemaIssueKind Kind { get; }

        public string EventName { get; }

        public string Detail { get; }

        public override string ToString() => $"{Kind} '{EventName}': {Detail}";
    }

    /// <summary>
    /// 게임이 쓰는 공통 이벤트 정의 (SPEC 5.6). 게임은 여기 있는 이름만 Track에 넘긴다.
    /// 제공사별 이름은 EventMapping이 바꾼다.
    /// </summary>
    public sealed class AnalyticsSchema
    {
        private readonly Dictionary<string, EventDefinition> _events = new Dictionary<string, EventDefinition>(StringComparer.Ordinal);

        public IEnumerable<EventDefinition> Events => _events.Values;

        public int Count => _events.Count;

        public AnalyticsSchema Define(string name, params ParamDefinition[] parameters)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Event name is empty.", nameof(name));
            _events[name] = new EventDefinition(name, parameters);
            return this;
        }

        /// <summary>
        /// 광고, 결제, 계정, 업적, 리소스 패키지가 공통 이벤트 통로로 내보내는 이벤트(PlatformEvents.Names)를 더한다.
        /// 게임 스키마에 넣어 두면 분석이 그 결과를 따로 코드 없이 기록한다.
        /// </summary>
        public AnalyticsSchema AddPlatformEvents()
        {
            Define("login",
                new ParamDefinition("provider", ParamType.String, true),
                new ParamDefinition("new_player", ParamType.Bool),
                new ParamDefinition("offline", ParamType.Bool));
            Define("ad_reward_granted",
                new ParamDefinition("placement", ParamType.String, true),
                new ParamDefinition("provider", ParamType.String, true),
                new ParamDefinition("amount", ParamType.Int));
            Define("purchase_completed",
                new ParamDefinition("product_id", ParamType.String, true),
                new ParamDefinition("provider", ParamType.String, true),
                new ParamDefinition("recovered", ParamType.Bool));
            Define("achievement_unlocked",
                new ParamDefinition("achievement_id", ParamType.String, true),
                new ParamDefinition("provider", ParamType.String, true));
            Define("content_downloaded",
                new ParamDefinition("label", ParamType.String, true),
                new ParamDefinition("provider", ParamType.String, true),
                new ParamDefinition("bytes", ParamType.Int));
            return this;
        }

        public bool Contains(string name) => name != null && _events.ContainsKey(name);

        public EventDefinition Find(string name) => name != null && _events.TryGetValue(name, out var e) ? e : null;

        /// <summary>이벤트 이름과 파라미터를 정의와 비교한다. 문제가 없으면 빈 목록.</summary>
        public List<SchemaIssue> Validate(string name, IReadOnlyDictionary<string, object> parameters)
        {
            var issues = new List<SchemaIssue>();
            var definition = Find(name);
            if (definition == null)
            {
                issues.Add(new SchemaIssue(SchemaIssueKind.UnknownEvent, name, "not in schema"));
                return issues;
            }

            foreach (var p in definition.Parameters)
            {
                object value = null;
                var has = parameters != null && parameters.TryGetValue(p.Name, out value) && value != null;
                if (!has)
                {
                    if (p.Required) issues.Add(new SchemaIssue(SchemaIssueKind.MissingParam, name, p.Name));
                    continue;
                }

                if (!Matches(p.Type, value))
                {
                    issues.Add(new SchemaIssue(SchemaIssueKind.WrongType, name, $"{p.Name}: expected {p.Type}, got {value.GetType().Name}"));
                }
            }

            if (parameters != null)
            {
                foreach (var key in parameters.Keys)
                {
                    if (definition.Find(key) == null) issues.Add(new SchemaIssue(SchemaIssueKind.UnknownParam, name, key));
                }
            }

            return issues;
        }

        private static bool Matches(ParamType type, object value)
        {
            switch (type)
            {
                case ParamType.String: return value is string;
                case ParamType.Int: return value is int || value is long || value is short || value is byte;
                case ParamType.Float: return value is float || value is double || value is decimal || value is int || value is long;
                case ParamType.Bool: return value is bool;
                default: return false;
            }
        }
    }
}
