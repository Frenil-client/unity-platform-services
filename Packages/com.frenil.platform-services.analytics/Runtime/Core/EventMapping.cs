using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>
    /// 공통 이벤트 이름을 제공사 이름(Firebase 이벤트 이름, Adjust 이벤트 토큰)으로 바꾸는 표.
    /// 표에 없는 이벤트는 그 제공사로 보내지 않는다. Identity면 공통 이름을 그대로 쓴다.
    /// </summary>
    public sealed class EventMapping
    {
        private readonly Dictionary<string, string> _map = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _excluded = new HashSet<string>(StringComparer.Ordinal);

        private EventMapping(bool identity)
        {
            IsIdentity = identity;
        }

        /// <summary>공통 이름을 그대로 쓴다 (fake, local-log).</summary>
        public static EventMapping Identity() => new EventMapping(true);

        /// <summary>공통 이름을 그대로 쓰되 이 이벤트들은 보내지 않는다.</summary>
        public static EventMapping IdentityExcept(IEnumerable<string> excluded)
        {
            var mapping = new EventMapping(true);
            if (excluded != null)
            {
                foreach (var name in excluded) mapping._excluded.Add(name);
            }

            return mapping;
        }

        public static EventMapping Table() => new EventMapping(false);

        public bool IsIdentity { get; }

        public IReadOnlyDictionary<string, string> Entries => _map;

        public EventMapping Map(string commonName, string providerName)
        {
            if (string.IsNullOrWhiteSpace(commonName)) throw new ArgumentException("Common name is empty.", nameof(commonName));
            _map[commonName] = providerName;
            return this;
        }

        public bool TryResolve(string commonName, out string providerName)
        {
            if (IsIdentity)
            {
                providerName = commonName;
                return !string.IsNullOrEmpty(commonName) && !_excluded.Contains(commonName);
            }

            return _map.TryGetValue(commonName ?? string.Empty, out providerName) && !string.IsNullOrWhiteSpace(providerName);
        }
    }

    /// <summary>제공사의 이름 규칙. null이면 검사하지 않는다.</summary>
    public interface IEventNameRule
    {
        /// <summary>규칙에 맞으면 null, 아니면 이유.</summary>
        string CheckEventName(string name);

        string CheckParamName(string name);
    }

    /// <summary>
    /// Firebase Analytics 이름 규칙: 영문자로 시작, 영문자·숫자·밑줄, 이벤트 40자·파라미터 40자 이하,
    /// firebase_, google_, ga_로 시작하면 안 된다.
    /// </summary>
    public sealed class FirebaseNameRule : IEventNameRule
    {
        private static readonly Regex s_pattern = new Regex("^[A-Za-z][A-Za-z0-9_]*$", RegexOptions.CultureInvariant);
        private static readonly string[] s_reservedPrefixes = { "firebase_", "google_", "ga_" };

        public static readonly FirebaseNameRule Instance = new FirebaseNameRule();

        public string CheckEventName(string name) => Check(name, 40);

        public string CheckParamName(string name) => Check(name, 40);

        private static string Check(string name, int maxLength)
        {
            if (string.IsNullOrEmpty(name)) return "empty";
            if (name.Length > maxLength) return $"longer than {maxLength}";
            if (!s_pattern.IsMatch(name)) return "must start with a letter and use only letters, digits, underscore";
            foreach (var prefix in s_reservedPrefixes)
            {
                if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return $"reserved prefix '{prefix}'";
            }

            return null;
        }
    }

    /// <summary>스키마와 매핑 표를 함께 검사한다. EditMode 테스트와 설정 창이 쓴다.</summary>
    public static class MappingCheck
    {
        public static List<SchemaIssue> Check(AnalyticsSchema schema, EventMapping mapping, IEventNameRule rule = null)
        {
            var issues = new List<SchemaIssue>();
            if (schema == null || mapping == null) return issues;

            foreach (var e in schema.Events)
            {
                if (!mapping.TryResolve(e.Name, out var providerName))
                {
                    issues.Add(new SchemaIssue(SchemaIssueKind.MissingMapping, e.Name, "no provider name"));
                    continue;
                }

                if (rule == null) continue;

                // 토큰 방식(Adjust)은 이름 규칙이 없다. 규칙은 이름을 그대로 쓰는 제공사에만 준다.
                var nameProblem = rule.CheckEventName(providerName);
                if (nameProblem != null) issues.Add(new SchemaIssue(SchemaIssueKind.InvalidName, e.Name, $"'{providerName}' {nameProblem}"));

                foreach (var p in e.Parameters)
                {
                    var paramProblem = rule.CheckParamName(p.Name);
                    if (paramProblem != null) issues.Add(new SchemaIssue(SchemaIssueKind.InvalidName, e.Name, $"param '{p.Name}' {paramProblem}"));
                }
            }

            return issues;
        }
    }
}
