using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Frenil.PlatformServices.Vendors.FirebaseWeb;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Analytics.FirebaseWeb
{
    /// <summary>
    /// WebGL용 Firebase Analytics(GA4) 제공사 (SPEC 6.2, M2). 이름 규칙은 Android Firebase와 같다(FirebaseNameRule).
    /// - 웹 설정에 measurementId가 없으면 분석이 꺼져 있어 보내기는 NotSupported(FIREBASE_WEB_NO_ANALYTICS).
    /// - 수집 동의 전에는 setAnalyticsCollectionEnabled(false). 초기화 전에 정한 값도 초기화 때 반영한다.
    /// - logEvent는 결과를 돌려주지 않는다. 확인은 GA4 DebugView(브라우저 확장 Google Analytics Debugger)에서 한다.
    /// </summary>
    public sealed class FirebaseWebAnalyticsProvider : AnalyticsProviderBase
    {
        public const string Id = "firebase-web";

        private static readonly IEventNameRule s_rule = new FirebaseNameRule();

        [Preserve]
        public FirebaseWebAnalyticsProvider(ProviderContext context)
            : base(context)
        {
        }

        public override IEventNameRule NameRule => s_rule;

        public override Awaitable<Result> InitializeAsync() => FirebaseWebBridge.InitializeAsync(ProviderId);

        public override Awaitable<Result> SendAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            if (!FirebaseWebBridge.IsInitialized)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotReady, "Firebase JS is not initialized.", ProviderId, "FIREBASE_WEB_NOT_INITIALIZED"));
            }

            if (!FirebaseWebBridge.LogEvent(eventName, ToJson(parameters)))
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported, "Web config has no measurementId.", ProviderId, "FIREBASE_WEB_NO_ANALYTICS"));
            }

            return AwaitableUtil.Completed(Result.Success);
        }

        public override void SetUserId(string playerId) => FirebaseWebBridge.SetUserId(playerId);

        public override void SetCollectionEnabled(bool enabled) => FirebaseWebBridge.SetCollectionEnabled(enabled);

        /// <summary>파라미터를 JSON 객체로. 문자열, 숫자, bool만 쓴다(그 밖은 문자열로).</summary>
        internal static string ToJson(IReadOnlyDictionary<string, object> parameters)
        {
            var json = new StringBuilder("{");
            if (parameters != null)
            {
                var first = true;
                foreach (var pair in parameters)
                {
                    if (!first) json.Append(',');
                    first = false;
                    AppendString(json, pair.Key);
                    json.Append(':');
                    switch (pair.Value)
                    {
                        case null: json.Append("null"); break;
                        case bool flag: json.Append(flag ? "true" : "false"); break;
                        case int number: json.Append(number.ToString(CultureInfo.InvariantCulture)); break;
                        case long number: json.Append(number.ToString(CultureInfo.InvariantCulture)); break;
                        case float number: json.Append(number.ToString("R", CultureInfo.InvariantCulture)); break;
                        case double number: json.Append(number.ToString("R", CultureInfo.InvariantCulture)); break;
                        default: AppendString(json, Convert.ToString(pair.Value, CultureInfo.InvariantCulture)); break;
                    }
                }
            }

            return json.Append('}').ToString();
        }

        private static void AppendString(StringBuilder json, string value)
        {
            json.Append('"');
            foreach (var c in value ?? string.Empty)
            {
                switch (c)
                {
                    case '"': json.Append("\\\""); break;
                    case '\\': json.Append("\\\\"); break;
                    case '\n': json.Append("\\n"); break;
                    case '\r': json.Append("\\r"); break;
                    case '\t': json.Append("\\t"); break;
                    default:
                        if (c < 0x20) json.Append("\\u").Append(((int)c).ToString("x4"));
                        else json.Append(c);
                        break;
                }
            }

            json.Append('"');
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AnalyticsCategory.Id, Id, context => new FirebaseWebAnalyticsProvider(context));
        }
    }
}
