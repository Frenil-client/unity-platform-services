using System.Collections.Generic;
using System.Linq;
using Frenil.PlatformServices.Analytics.Fake;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Analytics.Tests
{
    /// <summary>
    /// 동시 전송 흐름 (SPEC 5.3, 5.6, 6.2, 8장). 가짜 제공사 두 개(fake, fake-b), 즉시 지연으로 재현한다.
    /// </summary>
    public sealed class AnalyticsFlowTests
    {
        private MemoryConsentStore _disk;
        private PlayerContext _player;
        private AnalyticsSchema _schema;
        private List<string> _errors;
        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            PlatformEvents.ResetForTests();
            _disk = new MemoryConsentStore();
            _player = new PlayerContext();
            _schema = new AnalyticsSchema().AddPlatformEvents()
                .Define("stage_cleared", new ParamDefinition("stage", ParamType.Int, true));
            _errors = new List<string>();
            _warnings = new List<string>();
        }

        [TearDown]
        public void TearDown() => PlatformEvents.ResetForTests();

        private (AnalyticsService service, FakeAnalyticsProvider a, FakeAnalyticsProvider b) Launch(
            System.Action<FakeAnalyticsProvider, FakeAnalyticsProvider> configure = null, bool listen = false, bool expectReady = true)
        {
            var a = new FakeAnalyticsProvider(new ProviderContext(AnalyticsCategory.Id, "fake", null, _player)) { Delay = AwaitableUtil.ImmediateDelay };
            var b = new FakeAnalyticsProvider(new ProviderContext(AnalyticsCategory.Id, "fake-b", null, _player)) { Delay = AwaitableUtil.ImmediateDelay };
            configure?.Invoke(a, b);
            var service = new AnalyticsService(new AnalyticsProviderBase[] { a, b }, new AnalyticsDependencies
            {
                Schema = () => _schema,
                Store = () => _disk,
                Player = () => _player,
                Delay = AwaitableUtil.ImmediateDelay,
                LogError = _errors.Add,
                LogWarning = _warnings.Add,
                ListenPlatformEvents = listen,
            });
            var init = Run(service.InitializeAsync());
            Assert.AreEqual(expectReady, init.IsSuccess, init.ToString());
            return (service, a, b);
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        private static Dictionary<string, object> Stage(int n) => new Dictionary<string, object> { { "stage", n } };

        // ---------------------------------------------------------------- 동시 전송

        [Test]
        public void Track_GoesToEveryProvider()
        {
            var (service, a, b) = Launch();
            service.SetConsent(ConsentState.Granted);

            var report = Run(service.TrackAsync("stage_cleared", Stage(1)));

            Assert.AreEqual(2, report.SentCount, report.ToString());
            Assert.AreEqual("stage_cleared", a.Received.Single().Name);
            Assert.AreEqual(1, b.Received.Single().Parameters["stage"]);
        }

        [Test]
        public void OneProviderFails_OtherStillSent()
        {
            var (service, a, b) = Launch((_, fb) => fb.FailSend = true);
            service.SetConsent(ConsentState.Granted);

            var report = Run(service.TrackAsync("stage_cleared", Stage(2)));

            Assert.AreEqual(1, a.Received.Count);
            var failed = report.Providers.Single(p => p.ProviderId == "fake-b");
            Assert.AreEqual(TrackOutcome.Failed, failed.Outcome);
            Assert.AreEqual("FAKE_SEND", failed.Error.SdkCode);
            Assert.AreEqual(TrackOutcome.Sent, report.Providers.Single(p => p.ProviderId == "fake").Outcome);
        }

        [Test]
        public void OneProviderHangs_TimesOut_OtherStillSent()
        {
            var (service, a, _) = Launch((_, fb) => fb.HangSend = true);
            service.SetConsent(ConsentState.Granted);

            var report = Run(service.TrackAsync("stage_cleared", Stage(3)));

            Assert.AreEqual(1, a.Received.Count);
            var hung = report.Providers.Single(p => p.ProviderId == "fake-b");
            Assert.AreEqual(TrackOutcome.Failed, hung.Outcome);
            Assert.AreEqual(ErrorKind.Network, hung.Error.Kind);
        }

        [Test]
        public void OneProviderInitFails_OnlyOtherActive()
        {
            var (service, a, b) = Launch((fa, _) => fa.FailInitialize = true);
            service.SetConsent(ConsentState.Granted);

            CollectionAssert.AreEqual(new[] { "fake-b" }, service.ActiveProviders);
            Run(service.TrackAsync("stage_cleared", Stage(1)));
            Assert.AreEqual(0, a.Received.Count);
            Assert.AreEqual(1, b.Received.Count);
        }

        [Test]
        public void AllProvidersInitFail_ServiceFails()
        {
            var (service, _, _) = Launch((fa, fb) => { fa.FailInitialize = true; fb.FailInitialize = true; }, expectReady: false);
            Assert.AreEqual(ServiceState.Failed, service.State);
        }

        [Test]
        public void MissingMapping_SkipsThatProvider_WarnsOnce()
        {
            var (service, a, b) = Launch((_, fb) => fb.Unmap("stage_cleared"));
            service.SetConsent(ConsentState.Granted);

            var first = Run(service.TrackAsync("stage_cleared", Stage(1)));
            Run(service.TrackAsync("stage_cleared", Stage(2)));

            Assert.AreEqual(TrackOutcome.SkippedNoMapping, first.Providers.Single(p => p.ProviderId == "fake-b").Outcome);
            Assert.AreEqual(2, a.Received.Count);
            Assert.AreEqual(0, b.Received.Count);
            Assert.AreEqual(1, _warnings.Count(w => w.Contains("no mapping")), "매핑 누락 경고는 한 번만");
        }

        // ---------------------------------------------------------------- 스키마

        [Test]
        public void UnknownEvent_Rejected_ErrorLogged_NothingSent()
        {
            var (service, a, b) = Launch();
            service.SetConsent(ConsentState.Granted);

            var report = Run(service.TrackAsync("stage_clear", Stage(1)));

            Assert.IsTrue(report.Rejected);
            Assert.AreEqual(1, _errors.Count);
            Assert.AreEqual(0, a.Received.Count + b.Received.Count);
        }

        [Test]
        public void WrongParamType_Rejected()
        {
            var (service, a, _) = Launch();
            service.SetConsent(ConsentState.Granted);

            var report = Run(service.TrackAsync("stage_cleared", new Dictionary<string, object> { { "stage", "one" } }));

            Assert.AreEqual(SchemaIssueKind.WrongType, report.Issues.Single().Kind);
            Assert.AreEqual(0, a.Received.Count);
        }

        // ---------------------------------------------------------------- 동의

        [Test]
        public void BeforeConsent_Dropped_NotReplayedAfterConsent()
        {
            var (service, a, b) = Launch();

            var before = Run(service.TrackAsync("stage_cleared", Stage(1)));
            Assert.IsTrue(before.Dropped);
            Assert.IsFalse(a.CollectionEnabled, "동의 전에는 SDK 자체 수집도 끈다");

            service.SetConsent(ConsentState.Granted);
            Run(service.TrackAsync("stage_cleared", Stage(2)));

            Assert.AreEqual(1, service.DroppedCount);
            Assert.AreEqual(2, a.Received.Single().Parameters["stage"], "동의 전 이벤트는 보관했다가 보내지 않는다");
            Assert.AreEqual(1, b.Received.Count);
            Assert.IsTrue(a.CollectionEnabled);
        }

        [Test]
        public void Denied_Dropped_AndRemembered()
        {
            var (first, _, _) = Launch();
            first.SetConsent(ConsentState.Denied);

            var (second, a, _) = Launch();
            Assert.AreEqual(ConsentState.Denied, second.Consent, "다음 실행에도 남는다");
            Assert.IsTrue(Run(second.TrackAsync("stage_cleared", Stage(1))).Dropped);
            Assert.AreEqual(0, a.Received.Count);
        }

        [Test]
        public void Consent_AskedBeforeInit_SavedAndUsed()
        {
            // 게임이 서비스 초기화 전에 동의를 묻는다(초기화 1단계). 저장된 동의도 초기화 전에 읽힌다.
            var a = new FakeAnalyticsProvider(new ProviderContext(AnalyticsCategory.Id, "fake", null, _player)) { Delay = AwaitableUtil.ImmediateDelay };
            var service = new AnalyticsService(new AnalyticsProviderBase[] { a }, new AnalyticsDependencies
            {
                Schema = () => _schema,
                Store = () => _disk,
                Player = () => _player,
                Delay = AwaitableUtil.ImmediateDelay,
                LogError = _errors.Add,
                LogWarning = _warnings.Add,
                ListenPlatformEvents = false,
            });

            Assert.AreEqual(ConsentState.Unknown, service.Consent);
            service.SetConsent(ConsentState.Granted);
            Assert.AreEqual(ConsentGate.Serialize(ConsentState.Granted), _disk.Data);

            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);
            Assert.IsTrue(a.CollectionEnabled);
            Assert.AreEqual(1, Run(service.TrackAsync("stage_cleared", Stage(1))).SentCount);

            var (second, _, _) = Launch();
            Assert.AreEqual(ConsentState.Granted, second.Consent);
        }

        // ---------------------------------------------------------------- 사용자 ID

        [Test]
        public void PlayerId_FollowsPlayerContext()
        {
            _player.SetPlayerId("player-1");
            var (service, a, b) = Launch();
            service.SetConsent(ConsentState.Granted);
            Assert.AreEqual("player-1", a.UserId);

            _player.SetPlayerId("player-2");
            Run(service.TrackAsync("stage_cleared", Stage(1)));

            Assert.AreEqual("player-2", a.Received.Single().UserId);
            Assert.AreEqual("player-2", b.UserId);

            _player.SetPlayerId(null);
            Assert.IsNull(a.UserId, "로그아웃이면 비운다");
        }

        // ---------------------------------------------------------------- 공통 이벤트 통로

        [Test]
        public void PlatformEvents_AreTracked()
        {
            var (service, a, _) = Launch(listen: true);
            service.SetConsent(ConsentState.Granted);

            PlatformEvents.Emit("purchase", PlatformEvents.Names.PurchaseCompleted, new Dictionary<string, object>
            {
                { "product_id", "gem_100" }, { "provider", "fake" }, { "recovered", false },
            });

            Assert.AreEqual("purchase_completed", a.Received.Single().Name);
            Assert.AreEqual("gem_100", a.Received[0].Parameters["product_id"]);
        }

        [Test]
        public void PlatformEvents_BeforeInit_RecordedOnReady()
        {
            // 초기화 순서상 자동 로그인(계정 단계)이 분석(서비스 단계)보다 먼저 끝난다.
            _disk.Save(ConsentGate.Serialize(ConsentState.Granted));
            PlatformEvents.Emit("auth", PlatformEvents.Names.Login, new Dictionary<string, object>
            {
                { "provider", "fake" }, { "new_player", true }, { "offline", false },
            });
            Assert.AreEqual(1, PlatformEvents.BacklogCount);

            var (_, a, b) = Launch(listen: true);

            Assert.AreEqual("login", a.Received.Single().Name);
            Assert.AreEqual(1, b.Received.Count);
            Assert.AreEqual(0, PlatformEvents.BacklogCount);
        }

        [Test]
        public void PlatformEvents_Backlog_IsBounded()
        {
            for (var i = 0; i < PlatformEvents.BacklogLimit + 5; i++) PlatformEvents.Emit("ads", "x");
            Assert.AreEqual(PlatformEvents.BacklogLimit, PlatformEvents.BacklogCount);
            Assert.AreEqual(5, PlatformEvents.BacklogDropped);
        }

        [Test]
        public void PlatformEvents_NotInSchema_Ignored()
        {
            _schema = new AnalyticsSchema().Define("stage_cleared", new ParamDefinition("stage", ParamType.Int, true));
            var (service, a, _) = Launch(listen: true);
            service.SetConsent(ConsentState.Granted);

            PlatformEvents.Emit("ads", PlatformEvents.Names.AdRewardGranted, new Dictionary<string, object> { { "placement", "x" } });

            Assert.AreEqual(0, a.Received.Count);
            Assert.AreEqual(0, _errors.Count, "게임 스키마에 넣지 않은 공통 이벤트는 오류 없이 넘긴다");
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var (service, a, _) = Launch(listen: true);
            service.SetConsent(ConsentState.Granted);
            service.Dispose();

            PlatformEvents.Emit("auth", PlatformEvents.Names.Login, new Dictionary<string, object> { { "provider", "fake" } });
            _player.SetPlayerId("player-9");

            Assert.AreEqual(0, a.Received.Count, "Build로 버린 서비스가 이벤트를 두 번 기록하지 않는다");
            Assert.IsNull(a.UserId);
        }

        // ---------------------------------------------------------------- 매핑 검사

        [Test]
        public void CheckMappings_ReportsPerProvider()
        {
            _schema = new AnalyticsSchema().Define("stage-cleared");
            var (service, _, _) = Launch((fa, fb) =>
            {
                fa.UseFirebaseNameRule = true;
                fb.Unmap("stage-cleared");
            });

            var report = service.CheckMappings();

            Assert.AreEqual(SchemaIssueKind.InvalidName, report["fake"].Single().Kind);
            Assert.AreEqual(SchemaIssueKind.MissingMapping, report["fake-b"].Single().Kind);
        }
    }
}
