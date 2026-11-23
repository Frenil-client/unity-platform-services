using System;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>웹 결제 주문 상태 폴링 정책 (SPEC 6.4). 초기값은 구현하며 조정하고 기록한다.</summary>
    public sealed class PollingPolicy
    {
        public PollingPolicy(double initialIntervalSeconds = 2, double multiplier = 1.5, double maxIntervalSeconds = 10,
            double maxWaitSeconds = 120)
        {
            if (initialIntervalSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(initialIntervalSeconds));
            if (multiplier < 1) throw new ArgumentOutOfRangeException(nameof(multiplier));
            InitialIntervalSeconds = initialIntervalSeconds;
            Multiplier = multiplier;
            MaxIntervalSeconds = Math.Max(initialIntervalSeconds, maxIntervalSeconds);
            MaxWaitSeconds = maxWaitSeconds;
        }

        public static PollingPolicy Default { get; } = new PollingPolicy();

        public double InitialIntervalSeconds { get; }

        public double Multiplier { get; }

        public double MaxIntervalSeconds { get; }

        /// <summary>이 시간이 지나면 기다림을 풀고 "확인 중, 확인되면 지급"으로 안내한다. 주문은 대기열에 남는다.</summary>
        public double MaxWaitSeconds { get; }

        /// <summary>n번 조회한 뒤 다음 조회까지의 간격.</summary>
        public double IntervalAfter(int polls)
        {
            var seconds = InitialIntervalSeconds * Math.Pow(Multiplier, Math.Max(0, polls));
            return Math.Min(seconds, MaxIntervalSeconds);
        }
    }

    public enum PollAction
    {
        /// <summary>지금 조회한다. 조회한 뒤 OnPolled를 부른다.</summary>
        PollNow = 0,

        /// <summary>WaitUntilTicks까지 기다린다.</summary>
        Wait,

        /// <summary>최대 대기 시간이 지났다. 기다림을 푼다.</summary>
        GiveUp,
    }

    public readonly struct PollDecision
    {
        public PollDecision(PollAction action, long waitUntilTicks)
        {
            Action = action;
            WaitUntilTicks = waitUntilTicks;
        }

        public PollAction Action { get; }

        public long WaitUntilTicks { get; }
    }

    /// <summary>
    /// 주문 하나의 폴링 일정. 비동기를 쓰지 않고 호출할 때마다 "다음에 할 일"을 돌려준다.
    /// 시간을 넘겨받으므로 실제로 기다리지 않고 테스트한다 (SPEC 5.7).
    /// </summary>
    public sealed class PollingSchedule
    {
        private readonly long _startTicks;
        private long _nextPollTicks;

        public PollingSchedule(long startTicks, PollingPolicy policy = null)
        {
            Policy = policy ?? PollingPolicy.Default;
            _startTicks = startTicks;
            _nextPollTicks = startTicks + Seconds(Policy.InitialIntervalSeconds);
        }

        public PollingPolicy Policy { get; }

        public int Polls { get; private set; }

        public PollDecision Next(long nowTicks)
        {
            if (nowTicks - _startTicks >= Seconds(Policy.MaxWaitSeconds)) return new PollDecision(PollAction.GiveUp, nowTicks);
            if (nowTicks >= _nextPollTicks) return new PollDecision(PollAction.PollNow, nowTicks);

            // 최대 대기 시점을 넘겨 기다리지 않는다.
            var deadline = _startTicks + Seconds(Policy.MaxWaitSeconds);
            return new PollDecision(PollAction.Wait, Math.Min(_nextPollTicks, deadline));
        }

        public void OnPolled(long nowTicks)
        {
            Polls++;
            _nextPollTicks = nowTicks + Seconds(Policy.IntervalAfter(Polls));
        }

        /// <summary>탭이 다시 활성화됐다(결제 페이지에서 돌아옴). 바로 한 번 조회한다.</summary>
        public void OnResumed(long nowTicks)
        {
            _nextPollTicks = nowTicks;
        }

        private static long Seconds(double seconds) => TimeSpan.FromSeconds(seconds).Ticks;
    }
}
