using NUnit.Framework;

namespace Frenil.PlatformServices.Tests
{
    /// <summary>멈춘 시간을 뺀 시계 (SPEC 5.5). 광고·결제 창으로 백그라운드에 있던 시간을 시간 제한에서 뺀다.</summary>
    public sealed class PauseClockTests
    {
        private double _real;
        private PauseClock _clock;

        [SetUp]
        public void SetUp()
        {
            _real = 100;
            _clock = new PauseClock(() => _real);
        }

        [Test]
        public void NotPaused_FollowsRealTime()
        {
            var start = _clock.ActiveSeconds;
            _real += 5;
            Assert.AreEqual(5, _clock.ActiveSeconds - start, 1e-9);
        }

        [Test]
        public void Paused_DoesNotAdvance_ThenResumesWithoutJump()
        {
            var start = _clock.ActiveSeconds;
            _real += 2;
            _clock.SetPaused(AppLifecycle.AppPaused, true);
            _real += 600; // 광고를 띄운 채 10분 동안 홈 화면에 있었다

            Assert.AreEqual(2, _clock.ActiveSeconds - start, 1e-9, "멈춘 동안 흐르지 않는다(복귀 알림 전에 읽어도)");
            Assert.AreEqual(600, _clock.PausedSeconds, 1e-9);

            _clock.SetPaused(AppLifecycle.AppPaused, false);
            Assert.AreEqual(2, _clock.ActiveSeconds - start, 1e-9, "복귀해도 건너뛰지 않는다");

            _real += 3;
            Assert.AreEqual(5, _clock.ActiveSeconds - start, 1e-9);
        }

        [Test]
        public void TwoReasons_PausedUntilBothEnd()
        {
            var changes = 0;
            _clock.PausedChanged += _ => changes++;
            var start = _clock.ActiveSeconds;

            _clock.SetPaused("app", true);
            _real += 1;
            _clock.SetPaused("steam-overlay", true);
            _real += 1;
            _clock.SetPaused("app", false);
            Assert.IsTrue(_clock.IsPaused, "오버레이가 아직 열려 있다");
            _real += 1;
            _clock.SetPaused("steam-overlay", false);
            _real += 4;

            Assert.AreEqual(4, _clock.ActiveSeconds - start, 1e-9);
            Assert.AreEqual(2, changes, "멈춤과 재개를 한 번씩만 알린다");
        }

        [Test]
        public void SameReasonTwice_CountsOnce()
        {
            _clock.SetPaused("app", true);
            _clock.SetPaused("app", true);
            _clock.SetPaused("app", false);
            Assert.IsFalse(_clock.IsPaused);

            _clock.SetPaused("app", false);
            Assert.IsFalse(_clock.IsPaused, "켜지 않은 이유를 꺼도 무시한다");
        }
    }
}
