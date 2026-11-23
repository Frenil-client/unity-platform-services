using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Analytics.Fake
{
    /// <summary>가짜 제공사가 받은 이벤트 하나.</summary>
    public readonly struct FakeAnalyticsEvent
    {
        public FakeAnalyticsEvent(string name, IReadOnlyDictionary<string, object> parameters, string userId)
        {
            Name = name;
            Parameters = parameters;
            UserId = userId;
        }

        public string Name { get; }

        public IReadOnlyDictionary<string, object> Parameters { get; }

        /// <summary>보낼 때의 사용자 ID.</summary>
        public string UserId { get; }
    }

    /// <summary>
    /// SDK 없이 동작하는 가짜 분석 제공사. fake와 fake-b 두 개를 등록해 제공사 하나만 실패하는 상황을 SDK 없이 재현한다.
    /// 초기화 실패, 전송 실패, 전송 응답 없음, 지연, 매핑 누락, Firebase 이름 규칙을 주입한다.
    /// </summary>
    public sealed class FakeAnalyticsProvider : AnalyticsProviderBase
    {
        public static readonly IReadOnlyList<string> Ids = new[] { "fake", "fake-b" };

        private static readonly Dictionary<string, FakeAnalyticsProvider> s_latest = new Dictionary<string, FakeAnalyticsProvider>(StringComparer.Ordinal);

        private readonly List<FakeAnalyticsEvent> _received = new List<FakeAnalyticsEvent>();
        private readonly HashSet<string> _unmapped = new HashSet<string>(StringComparer.Ordinal);
        private string _userId;

        [Preserve]
        public FakeAnalyticsProvider(ProviderContext context)
            : base(context)
        {
            s_latest[context.ProviderId] = this;
        }

        /// <summary>이 ID로 가장 최근에 만들어진 인스턴스.</summary>
        public static FakeAnalyticsProvider Latest(string providerId) =>
            s_latest.TryGetValue(providerId, out var provider) ? provider : null;

        public bool FailInitialize { get; set; }

        /// <summary>전송이 실패한다(Sdk).</summary>
        public bool FailSend { get; set; }

        /// <summary>전송 결과가 오지 않는다(SDK 콜백 누락). 서비스의 제한 시간에 걸린다.</summary>
        public bool HangSend { get; set; }

        public float SendDelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        /// <summary>Firebase 이름 규칙으로 매핑을 검사하게 한다.</summary>
        public bool UseFirebaseNameRule { get; set; }

        public IReadOnlyList<FakeAnalyticsEvent> Received => _received;

        public string UserId => _userId;

        public bool CollectionEnabled { get; private set; }

        /// <summary>이 공통 이벤트를 매핑에서 뺀다(이 제공사로 보내지 않음).</summary>
        public void Unmap(string commonName) => _unmapped.Add(commonName);

        public void ResetScenario()
        {
            FailInitialize = false;
            FailSend = false;
            HangSend = false;
            SendDelaySeconds = 0f;
            UseFirebaseNameRule = false;
            _unmapped.Clear();
            _received.Clear();
        }

        public override EventMapping Mapping => _unmapped.Count == 0 ? EventMapping.Identity() : EventMapping.IdentityExcept(_unmapped);

        public override IEventNameRule NameRule => UseFirebaseNameRule ? FirebaseNameRule.Instance : null;

        public override Awaitable<Result> InitializeAsync()
        {
            return AwaitableUtil.Completed(FailInitialize
                ? Result.Fail(ErrorKind.Sdk, "Fake analytics initialize failure.", ProviderId, "FAKE_INIT")
                : Result.Success);
        }

        public override Awaitable<Result> SendAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            if (HangSend) return AwaitableUtil.Never<Result>();
            if (SendDelaySeconds > 0f) return SendLaterAsync(eventName, parameters);
            return AwaitableUtil.Completed(Receive(eventName, parameters));
        }

        public override void SetUserId(string playerId) => _userId = playerId;

        public override void SetCollectionEnabled(bool enabled) => CollectionEnabled = enabled;

        private async Awaitable<Result> SendLaterAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            await Delay(SendDelaySeconds);
            return Receive(eventName, parameters);
        }

        private Result Receive(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            if (FailSend) return Result.Fail(ErrorKind.Sdk, "Fake analytics send failure.", ProviderId, "FAKE_SEND");
            _received.Add(new FakeAnalyticsEvent(eventName, parameters, _userId));
            return Result.Success;
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            s_latest.Clear();
            foreach (var id in Ids)
            {
                ProviderRegistry.Register(AnalyticsCategory.Id, id, context => new FakeAnalyticsProvider(context));
            }
        }
    }
}
