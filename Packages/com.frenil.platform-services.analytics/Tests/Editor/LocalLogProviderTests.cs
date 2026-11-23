using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frenil.PlatformServices.Analytics.Fake;
using Frenil.PlatformServices.Analytics.LocalLog;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics.Tests
{
    /// <summary>local-log 제공사: 한 줄 형식, 파일 기록, 크기 넘김, 동의 전 미기록, 다른 제공사와 동시 전송.</summary>
    public sealed class LocalLogProviderTests
    {
        private string _folder;
        private PlayerContext _player;

        [SetUp]
        public void SetUp()
        {
            PlatformEvents.ResetForTests();
            _folder = Path.Combine(Path.GetTempPath(), "ps-local-log-" + Guid.NewGuid().ToString("N"));
            _player = new PlayerContext();
        }

        [TearDown]
        public void TearDown()
        {
            PlatformEvents.ResetForTests();
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private string LogPath => Path.Combine(_folder, "events.jsonl");

        private LocalLogAnalyticsProvider NewLog() =>
            new LocalLogAnalyticsProvider(new ProviderContext(AnalyticsCategory.Id, LocalLogAnalyticsProvider.Id, null, _player), LogPath)
            {
                Now = () => new DateTime(2026, 11, 23, 8, 15, 2, 120, DateTimeKind.Utc),
            };

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        [Test]
        public void Line_IsStableJson()
        {
            var line = EventLogLine.Format(new DateTime(2026, 11, 23, 8, 15, 2, 120, DateTimeKind.Utc), "player-1", "purchase_completed",
                new Dictionary<string, object> { { "recovered", false }, { "product_id", "gem \"100\"" }, { "amount", 30 }, { "time", 41.2f } });

            Assert.AreEqual(
                "{\"time\":\"2026-11-23T08:15:02.120Z\",\"user\":\"player-1\",\"event\":\"purchase_completed\"," +
                "\"params\":{\"amount\":30,\"product_id\":\"gem \\\"100\\\"\",\"recovered\":false,\"time\":41.2}}", line);
        }

        [Test]
        public void Line_NoUserNoParams()
        {
            Assert.AreEqual("{\"time\":\"2026-11-23T08:15:02.120Z\",\"user\":null,\"event\":\"login\",\"params\":{}}",
                EventLogLine.Format(new DateTime(2026, 11, 23, 8, 15, 2, 120, DateTimeKind.Utc), null, "login", null));
        }

        [Test]
        public void Send_AppendsLines_WithUserId()
        {
            var log = NewLog();
            Assert.IsTrue(Run(log.InitializeAsync()).IsSuccess);
            log.SetUserId("player-7");

            Run(log.SendAsync("stage_cleared", new Dictionary<string, object> { { "stage", 1 } }));
            Run(log.SendAsync("stage_cleared", new Dictionary<string, object> { { "stage", 2 } }));

            var lines = File.ReadAllLines(LogPath);
            Assert.AreEqual(2, lines.Length);
            StringAssert.Contains("\"user\":\"player-7\"", lines[1]);
            StringAssert.Contains("\"stage\":2", lines[1]);
            CollectionAssert.AreEqual(lines, log.ReadTail(5));
        }

        [Test]
        public void OverMaxBytes_RotatesOneGeneration()
        {
            var log = NewLog();
            Run(log.InitializeAsync());
            log.MaxBytes = 10;

            Run(log.SendAsync("a", null));
            Run(log.SendAsync("b", null));
            Run(log.SendAsync("c", null));

            StringAssert.Contains("\"event\":\"c\"", File.ReadAllText(LogPath));
            StringAssert.Contains("\"event\":\"b\"", File.ReadAllText(LogPath + ".1"));
            Assert.AreEqual(1, File.ReadAllLines(LogPath).Length);
        }

        [Test]
        public void WithFake_BothReceive_NothingBeforeConsent()
        {
            var log = NewLog();
            var fake = new FakeAnalyticsProvider(new ProviderContext(AnalyticsCategory.Id, "fake", null, _player)) { Delay = AwaitableUtil.ImmediateDelay };
            var service = new AnalyticsService(new AnalyticsProviderBase[] { fake, log }, new AnalyticsDependencies
            {
                Schema = () => new AnalyticsSchema().AddPlatformEvents(),
                Store = () => new MemoryConsentStore(),
                Player = () => _player,
                Delay = AwaitableUtil.ImmediateDelay,
                LogError = _ => { },
                LogWarning = _ => { },
                ListenPlatformEvents = true,
            });
            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);

            var reports = new List<TrackReport>();
            service.Tracked += reports.Add;

            PlatformEvents.Emit("auth", PlatformEvents.Names.Login, new Dictionary<string, object> { { "provider", "fake" }, { "new_player", true }, { "offline", false } });
            Assert.IsFalse(File.Exists(LogPath) && File.ReadAllText(LogPath).Length > 0, "동의 전 이벤트는 파일에도 남지 않는다");

            service.SetConsent(ConsentState.Granted);
            PlatformEvents.Emit("auth", PlatformEvents.Names.Login, new Dictionary<string, object> { { "provider", "fake" }, { "new_player", false }, { "offline", false } });

            Assert.AreEqual(1, fake.Received.Count);
            StringAssert.Contains("\"event\":\"login\"", File.ReadAllText(LogPath));
            Assert.AreEqual(2, reports.Count, "Tracked는 버림까지 알린다");
            Assert.IsTrue(reports[0].Dropped);
            Assert.AreEqual(2, reports[1].SentCount);
            service.Dispose();
        }
    }
}
