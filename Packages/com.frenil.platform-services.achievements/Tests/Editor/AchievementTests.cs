using System;
using System.Collections.Generic;
using System.Linq;
using Frenil.PlatformServices.Achievements.Fake;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Achievements.Tests
{
    /// <summary>업적 기록 규칙과 흐름 (SPEC 6.6). 가짜 플랫폼, 메모리 저장소. 서비스를 다시 만들면 앱 재시작이다.</summary>
    public sealed class AchievementTests
    {
        private static readonly AchievementDefinition[] Definitions =
        {
            new AchievementDefinition("first_purchase", 1, "ACH_FIRST_PURCHASE"),
            new AchievementDefinition("watch_ads", 5),
        };

        private MemoryAchievementStore _disk;
        private PlayerContext _player;
        private List<string> _warnings;
        private List<PlatformEvent> _events;
        private IDisposable _recording;

        [SetUp]
        public void SetUp()
        {
            FakeAchievementPlatform.Clear();
            PlatformEvents.ResetForTests();
            _disk = new MemoryAchievementStore();
            _player = new PlayerContext();
            _player.SetPlayerId("player-1");
            _warnings = new List<string>();
            _events = new List<PlatformEvent>();
            _recording = PlatformEvents.Record(_events.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _recording.Dispose();
            PlatformEvents.ResetForTests();
            FakeAchievementPlatform.Clear();
        }

        private AchievementService Launch(Action<FakeAchievementProvider> configure = null, bool allowReset = true)
        {
            var provider = new FakeAchievementProvider(new ProviderContext(AchievementsCategory.Id, FakeAchievementProvider.Id, null, _player))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
            configure?.Invoke(provider);
            var service = new AchievementService(provider, new AchievementDependencies
            {
                Definitions = () => Definitions,
                Store = () => _disk,
                Player = () => _player,
                Delay = AwaitableUtil.ImmediateDelay,
                AllowReset = allowReset,
                LogWarning = _warnings.Add,
            });
            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);
            return service;
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        private static (int progress, bool unlocked) OnPlatform(string platformId) =>
            FakeAchievementPlatform.Of("player-1").TryGetValue(platformId, out var v) ? v : (0, false);

        // ---------------------------------------------------------------- 기록 규칙

        [Test]
        public void Ledger_ProgressNeverDecreases_UnlockOnce()
        {
            var ledger = new AchievementLedger(Definitions);
            Assert.AreEqual(LedgerChange.Progressed, ledger.Report("watch_ads", 3));
            Assert.AreEqual(LedgerChange.None, ledger.Report("watch_ads", 2), "줄어드는 보고는 무시");
            Assert.AreEqual(LedgerChange.Unlocked, ledger.Report("watch_ads", 99));
            Assert.AreEqual(5, ledger.Get("watch_ads").Progress, "목표에서 멈춘다");
            Assert.AreEqual(LedgerChange.None, ledger.Unlock("watch_ads"), "달성은 한 번");
        }

        [Test]
        public void Ledger_RoundTrip_KeepsPending()
        {
            var ledger = new AchievementLedger(Definitions);
            ledger.Unlock("first_purchase");
            ledger.Report("watch_ads", 2);
            ledger.MarkSynced("watch_ads");

            var copy = new AchievementLedger(Definitions);
            Assert.AreEqual(2, copy.Load(ledger.Serialize()));
            Assert.IsTrue(copy.Get("first_purchase").Unlocked);
            Assert.IsTrue(copy.Get("first_purchase").Pending);
            Assert.IsFalse(copy.Get("watch_ads").Pending);
            Assert.AreEqual(0, copy.Load("garbage"));
        }

        [Test]
        public void Ledger_Merge_TakesHigher()
        {
            var ledger = new AchievementLedger(Definitions);
            ledger.Report("watch_ads", 3);
            ledger.Merge("watch_ads", 1, false);
            Assert.IsTrue(ledger.Get("watch_ads").Pending, "기기가 앞서면 반영 대기");
            ledger.Merge("watch_ads", 4, false);
            Assert.AreEqual(4, ledger.Get("watch_ads").Progress);
            Assert.IsFalse(ledger.Get("watch_ads").Pending);
            ledger.Merge("first_purchase", 0, true);
            Assert.IsTrue(ledger.Get("first_purchase").Unlocked);
        }

        // ---------------------------------------------------------------- 흐름

        [Test]
        public void Unlock_ReachesPlatform_EventOnce()
        {
            var service = Launch();
            var unlocked = new List<AchievementState>();
            service.Unlocked += unlocked.Add;

            Assert.IsTrue(Run(service.UnlockAsync("first_purchase")).Value.Unlocked);
            Run(service.UnlockAsync("first_purchase"));

            Assert.AreEqual((1, true), OnPlatform("ACH_FIRST_PURCHASE"), "플랫폼 이름으로 보냈다");
            Assert.AreEqual(1, unlocked.Count);
            Assert.AreEqual(1, _events.Count(e => e.Name == PlatformEvents.Names.AchievementUnlocked));
            Assert.AreEqual("first_purchase", _events.Single().Parameters["achievement_id"]);
            Assert.AreEqual(0, service.PendingCount);
        }

        [Test]
        public void Progress_Increment_UnlocksAtTarget()
        {
            var service = Launch();
            for (var i = 0; i < 4; i++) Run(service.IncrementAsync("watch_ads"));
            Assert.AreEqual((4, false), OnPlatform("watch_ads"));

            var last = Run(service.IncrementAsync("watch_ads")).Value;
            Assert.IsTrue(last.Unlocked);
            Assert.AreEqual((5, true), OnPlatform("watch_ads"));
        }

        [Test]
        public void Offline_RecordedLocally_SentOnNextLaunch()
        {
            var service = Launch(p => p.Offline = true);
            var state = Run(service.UnlockAsync("first_purchase")).Value;

            Assert.IsTrue(state.Unlocked);
            Assert.IsTrue(state.Pending);
            Assert.AreEqual(1, service.PendingCount);
            Assert.AreEqual((0, false), OnPlatform("ACH_FIRST_PURCHASE"));
            Assert.AreEqual(1, _events.Count, "기기에서 달성했으면 알린다(반영은 나중)");

            var online = Launch();
            Assert.AreEqual(0, online.PendingCount, "초기화 뒤 동기화로 보냈다");
            Assert.AreEqual((1, true), OnPlatform("ACH_FIRST_PURCHASE"));
            Assert.AreEqual(1, _events.Count, "재시작으로 다시 알리지 않는다");
        }

        [Test]
        public void SetFails_SyncRetries()
        {
            var service = Launch(p => p.FailSet = true);
            Run(service.ReportProgressAsync("watch_ads", 2));
            Assert.AreEqual(1, service.PendingCount);

            FakeAchievementProvider.Latest.FailSet = false;
            Assert.AreEqual(1, Run(service.SyncAsync()));
            Assert.AreEqual((2, false), OnPlatform("watch_ads"));
        }

        [Test]
        public void Hang_TimesOut_StaysPending()
        {
            var service = Launch();
            FakeAchievementProvider.Latest.Hang = true;
            var state = Run(service.UnlockAsync("first_purchase")).Value;
            Assert.IsTrue(state.Pending);
            Assert.AreEqual(1, _warnings.Count(w => w.Contains("retried")));
        }

        [Test]
        public void OtherDeviceUnlock_MergedOnLaunch_NoEvent()
        {
            FakeAchievementPlatform.UnlockFromOtherDevice("player-1", "ACH_FIRST_PURCHASE", 1);
            var service = Launch();

            Assert.IsTrue(service.All.Single(a => a.Id == "first_purchase").Unlocked);
            Assert.AreEqual(0, _events.Count);
            Assert.AreEqual(0, Run(service.SyncAsync()));
        }

        [Test]
        public void Unknown_Rejected()
        {
            var result = Run(Launch().UnlockAsync("nope"));
            Assert.AreEqual("ACH_UNKNOWN", result.Error.SdkCode);
        }

        [Test]
        public void PlayerSwitch_LoadsThatPlayersRecord()
        {
            var service = Launch();
            Run(service.UnlockAsync("first_purchase"));

            _player.SetPlayerId("player-2");
            Assert.IsFalse(service.All.Single(a => a.Id == "first_purchase").Unlocked, "다른 사용자 기록");

            _player.SetPlayerId("player-1");
            Assert.IsTrue(service.All.Single(a => a.Id == "first_purchase").Unlocked);
            service.Dispose();
        }

        [Test]
        public void Reset_OnlyInDevelopment()
        {
            var service = Launch();
            Run(service.UnlockAsync("first_purchase"));
            Assert.IsTrue(Run(service.ResetAllAsync()).IsSuccess);
            Assert.IsFalse(service.All.Any(a => a.Unlocked));
            Assert.AreEqual((0, false), OnPlatform("ACH_FIRST_PURCHASE"));

            var release = Launch(allowReset: false);
            Assert.AreEqual(ErrorKind.NotSupported, Run(release.ResetAllAsync()).Error.Kind);
        }
    }
}
