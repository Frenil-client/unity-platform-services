using System;
using System.Collections.Generic;
using Firebase.Analytics;
using Frenil.PlatformServices.Vendors.Firebase;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Analytics.Firebase
{
    /// <summary>
    /// Firebase Analytics 제공사 (SPEC 6.2). 이름은 공통 이름을 그대로 쓰고, 이름 규칙(영문자 시작, 40자, 예약 접두어)은 FirebaseNameRule로 검사한다.
    /// - 수집 동의 전에는 SDK 자체 수집(자동 이벤트)도 끈다: 초기화 직후 꺼 두고 SetCollectionEnabled(true)에서 켠다.
    /// - 파라미터: 문자열은 그대로, 정수와 bool(0, 1)은 long, 실수는 double.
    /// - LogEvent는 SDK가 모아 보내므로 결과를 알 수 없다. 보낸 것으로 보고 성공을 돌려준다. 확인은 DebugView에서 한다.
    /// - 에디터(데스크톱)에서는 SDK가 아무것도 보내지 않는다. 기기에서 확인한다.
    /// </summary>
    public sealed class FirebaseAnalyticsProvider : AnalyticsProviderBase
    {
        public const string Id = "firebase";

        private static readonly IEventNameRule s_rule = new FirebaseNameRule();
        private bool _collectionEnabled;

        [Preserve]
        public FirebaseAnalyticsProvider(ProviderContext context)
            : base(context)
        {
        }

        public override IEventNameRule NameRule => s_rule;

        public override async Awaitable<Result> InitializeAsync()
        {
            var result = await FirebaseVendor.InitializeAsync(ProviderId);
            if (result.IsSuccess) FirebaseAnalytics.SetAnalyticsCollectionEnabled(_collectionEnabled);
            return result;
        }

        public override Awaitable<Result> SendAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            if (!FirebaseVendor.IsInitialized)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotReady, "Firebase is not initialized.", ProviderId, "FIREBASE_NOT_INITIALIZED"));
            }

            try
            {
                if (parameters == null || parameters.Count == 0)
                {
                    FirebaseAnalytics.LogEvent(eventName);
                }
                else
                {
                    var list = new List<Parameter>(parameters.Count);
                    foreach (var pair in parameters) list.Add(ToParameter(pair.Key, pair.Value));
                    FirebaseAnalytics.LogEvent(eventName, list.ToArray());
                }

                return AwaitableUtil.Completed(Result.Success);
            }
            catch (Exception e)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, e.Message, ProviderId, "FIREBASE_LOG"));
            }
        }

        public override void SetUserId(string playerId)
        {
            if (FirebaseVendor.IsInitialized) FirebaseAnalytics.SetUserId(playerId);
        }

        public override void SetCollectionEnabled(bool enabled)
        {
            _collectionEnabled = enabled;
            if (FirebaseVendor.IsInitialized) FirebaseAnalytics.SetAnalyticsCollectionEnabled(enabled);
        }

        internal static Parameter ToParameter(string name, object value)
        {
            switch (value)
            {
                case null: return new Parameter(name, string.Empty);
                case string text: return new Parameter(name, text);
                case bool flag: return new Parameter(name, flag ? 1L : 0L);
                case int number: return new Parameter(name, (long)number);
                case long number: return new Parameter(name, number);
                case float number: return new Parameter(name, (double)number);
                case double number: return new Parameter(name, number);
                default: return new Parameter(name, Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AnalyticsCategory.Id, Id, context => new FirebaseAnalyticsProvider(context));
        }
    }
}
