using System;
using NUnit.Framework;

namespace Frenil.PlatformServices.Purchase.Tests
{
    /// <summary>웹 결제 폴링 정책 (SPEC 6.4). 시간을 넘겨 실제로 기다리지 않는다.</summary>
    public sealed class PollingScheduleTests
    {
        private static readonly long T0 = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc).Ticks;

        private static long At(double seconds) => T0 + TimeSpan.FromSeconds(seconds).Ticks;

        [Test]
        public void FirstPoll_After2Seconds()
        {
            var schedule = new PollingSchedule(T0);

            var before = schedule.Next(At(1));
            Assert.AreEqual(PollAction.Wait, before.Action);
            Assert.AreEqual(At(2), before.WaitUntilTicks);
            Assert.AreEqual(PollAction.PollNow, schedule.Next(At(2)).Action);
        }

        [Test]
        public void Interval_Grows1_5x_UpTo10Seconds()
        {
            var policy = PollingPolicy.Default;

            Assert.AreEqual(3.0, policy.IntervalAfter(1), 1e-9);
            Assert.AreEqual(4.5, policy.IntervalAfter(2), 1e-9);
            Assert.AreEqual(6.75, policy.IntervalAfter(3), 1e-9);
            Assert.AreEqual(10.0, policy.IntervalAfter(4), 1e-9, "10.125는 10으로 자른다");
            Assert.AreEqual(10.0, policy.IntervalAfter(10), 1e-9);
        }

        [Test]
        public void AfterPoll_WaitsNextInterval()
        {
            var schedule = new PollingSchedule(T0);
            schedule.OnPolled(At(2));

            Assert.AreEqual(PollAction.Wait, schedule.Next(At(4)).Action);
            Assert.AreEqual(At(5), schedule.Next(At(4)).WaitUntilTicks, "2초 + 3초");
            Assert.AreEqual(PollAction.PollNow, schedule.Next(At(5)).Action);
        }

        [Test]
        public void Resumed_PollsImmediately()
        {
            var schedule = new PollingSchedule(T0);
            schedule.OnPolled(At(2));

            schedule.OnResumed(At(3));

            Assert.AreEqual(PollAction.PollNow, schedule.Next(At(3)).Action, "탭이 다시 활성화되면 바로 조회");
        }

        [Test]
        public void After120Seconds_GivesUp()
        {
            var schedule = new PollingSchedule(T0);

            Assert.AreEqual(PollAction.GiveUp, schedule.Next(At(120)).Action);
        }

        [Test]
        public void Wait_NeverPassesDeadline()
        {
            // 10초 간격 정책: 115초에 조회하면 다음 조회는 125초지만 최대 대기는 120초다.
            var schedule = new PollingSchedule(T0, new PollingPolicy(initialIntervalSeconds: 10, maxIntervalSeconds: 10));
            schedule.OnPolled(At(115));

            var decision = schedule.Next(At(116));

            Assert.AreEqual(PollAction.Wait, decision.Action);
            Assert.AreEqual(At(120), decision.WaitUntilTicks, "다음 조회(125초)보다 최대 대기(120초)가 먼저");
        }

        [Test]
        public void FullRun_PollCountWithin120Seconds()
        {
            var schedule = new PollingSchedule(T0);
            var now = T0;
            while (true)
            {
                var decision = schedule.Next(now);
                if (decision.Action == PollAction.GiveUp) break;
                if (decision.Action == PollAction.PollNow) schedule.OnPolled(now);
                else now = decision.WaitUntilTicks;
            }

            // 2, 5, 9.5, 16.25초, 그 뒤 10초 간격 26.25 ... 116.25초(10번): 모두 14번 조회
            Assert.AreEqual(14, schedule.Polls);
        }
    }
}
