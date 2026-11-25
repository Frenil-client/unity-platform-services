using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>카테고리가 공통 이벤트 통로로 내보내는 일 하나 (SPEC 5.6).</summary>
    public sealed class PlatformEvent
    {
        private static readonly IReadOnlyDictionary<string, object> s_empty = new Dictionary<string, object>();

        public PlatformEvent(string source, string name, IReadOnlyDictionary<string, object> parameters)
        {
            Source = source;
            Name = name;
            Parameters = parameters ?? s_empty;
        }

        /// <summary>내보낸 카테고리 ID (ads, purchase, auth).</summary>
        public string Source { get; }

        /// <summary>공통 이벤트 이름. 분석 스키마의 이름과 같다.</summary>
        public string Name { get; }

        public IReadOnlyDictionary<string, object> Parameters { get; }
    }

    /// <summary>
    /// 공통 이벤트 통로. 광고, 결제, 계정 패키지는 분석 패키지를 참조하지 않고 결과를 여기로 내보낸다.
    /// 분석 서비스가 기록자로 등록해 받는다. 기록자가 없는 동안(분석 초기화 전, 분석 미설치)은 최근 것만 쌓아 둔다.
    /// </summary>
    public static class PlatformEvents
    {
        /// <summary>패키지가 내보내는 공통 이벤트 이름.</summary>
        public static class Names
        {
            /// <summary>로그인(서버 확인 또는 오프라인 이어 쓰기). provider, new_player, offline.</summary>
            public const string Login = "login";

            /// <summary>서버가 광고 보상 지급을 확인했다. placement, provider, amount.</summary>
            public const string AdRewardGranted = "ad_reward_granted";

            /// <summary>서버가 구매 지급을 확인했다. product_id, provider, recovered.</summary>
            public const string PurchaseCompleted = "purchase_completed";

            /// <summary>이 기기에서 업적을 달성했다. achievement_id, provider.</summary>
            public const string AchievementUnlocked = "achievement_unlocked";

            /// <summary>리소스 라벨을 끝까지 받았다. label, provider, bytes.</summary>
            public const string ContentDownloaded = "content_downloaded";
        }

        /// <summary>기록자가 없을 때 쌓아 두는 최대 개수. 넘으면 오래된 것부터 버린다.</summary>
        public const int BacklogLimit = 64;

        private static readonly Queue<PlatformEvent> s_backlog = new Queue<PlatformEvent>();
        private static readonly List<Action<PlatformEvent>> s_recorders = new List<Action<PlatformEvent>>();

        /// <summary>지켜보기만 하는 구독(디버그 화면 등). 구독 전에 나간 이벤트는 받지 않는다.</summary>
        public static event Action<PlatformEvent> Emitted;

        /// <summary>기록자가 없어 쌓여 있는 이벤트 수.</summary>
        public static int BacklogCount => s_backlog.Count;

        /// <summary>대기열이 넘쳐 버린 이벤트 수.</summary>
        public static int BacklogDropped { get; private set; }

        /// <summary>
        /// 기록자(분석 서비스)로 등록한다. 기록자가 하나도 없던 동안 쌓인 이벤트를 먼저 넘긴다.
        /// 초기화 순서상 자동 로그인(계정 단계)이 분석보다 먼저 끝나므로, 그 사이의 이벤트를 잃지 않기 위해서다.
        /// 돌려받은 값을 Dispose하면 등록을 푼다.
        /// </summary>
        public static IDisposable Record(Action<PlatformEvent> recorder)
        {
            if (recorder == null) throw new ArgumentNullException(nameof(recorder));
            s_recorders.Add(recorder);

            if (s_backlog.Count > 0)
            {
                var pending = s_backlog.ToArray();
                s_backlog.Clear();
                foreach (var e in pending) Invoke(recorder, e);
            }

            return new Registration(recorder);
        }

        public static void Emit(string source, string name, IReadOnlyDictionary<string, object> parameters = null)
        {
            var e = new PlatformEvent(source, name, parameters);

            if (s_recorders.Count == 0)
            {
                if (s_backlog.Count >= BacklogLimit)
                {
                    s_backlog.Dequeue();
                    BacklogDropped++;
                }

                s_backlog.Enqueue(e);
            }
            else
            {
                foreach (var recorder in s_recorders.ToArray()) Invoke(recorder, e);
            }

            var handlers = Emitted;
            if (handlers == null) return;
            foreach (Action<PlatformEvent> handler in handlers.GetInvocationList()) Invoke(handler, e);
        }

        /// <summary>받는 쪽 예외가 내보낸 쪽 흐름(지급, 로그인)을 멈추지 않게 한다.</summary>
        private static void Invoke(Action<PlatformEvent> handler, PlatformEvent e)
        {
            try
            {
                handler(e);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private sealed class Registration : IDisposable
        {
            private Action<PlatformEvent> _recorder;

            public Registration(Action<PlatformEvent> recorder) => _recorder = recorder;

            public void Dispose()
            {
                if (_recorder == null) return;
                s_recorders.Remove(_recorder);
                _recorder = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ResetForTests();

        /// <summary>테스트가 구독, 기록자, 대기열을 지운다.</summary>
        public static void ResetForTests()
        {
            Emitted = null;
            s_recorders.Clear();
            s_backlog.Clear();
            BacklogDropped = 0;
        }
    }
}
