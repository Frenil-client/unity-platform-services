using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Content.Fake;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Content.Tests
{
    /// <summary>리소스 흐름 (SPEC 6.7). fake 제공사의 흉내 모드만 쓴다(실제 Addressables를 건드리지 않는다).</summary>
    public sealed class ContentTests
    {
        private const string Boot = "boot";
        private const string Chapter = "chapter-2";

        private List<PlatformEvent> _events;
        private IDisposable _recording;
        private TextAsset _asset;

        [SetUp]
        public void SetUp()
        {
            FakeContent.Clear();
            FakeContent.BootBytes = 1000;
            FakeContent.LabelBytes = 400;
            FakeContent.BytesPerSecond = 2000;
            ContentCounters.ResetForTests();
            PlatformEvents.ResetForTests();
            PlatformContent.Configure(Boot);
            _events = new List<PlatformEvent>();
            _recording = PlatformEvents.Record(_events.Add);
            _asset = new TextAsset("hello");
        }

        [TearDown]
        public void TearDown()
        {
            _recording.Dispose();
            PlatformEvents.ResetForTests();
            PlatformContent.Configure(null);
            FakeContent.Clear();
            UnityEngine.Object.DestroyImmediate(_asset);
        }

        private static ContentService Launch()
        {
            var provider = new FakeContentProvider(new ProviderContext(ContentCategory.Id, FakeContentProvider.Id, null, new PlayerContext()))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
            return new ContentService(provider);
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        [Test]
        public void UpToDate_NothingToDownload()
        {
            FakeContent.Mode = FakeContentMode.UpToDate;
            var check = Run(Launch().CheckAsync());
            Assert.IsTrue(check.IsSuccess);
            Assert.IsFalse(check.Value.HasUpdate);
            Assert.IsFalse(check.Value.CatalogUpdated);
        }

        [Test]
        public void UpdateAvailable_ReportsBootBytes_AndDownloadEmitsEvent()
        {
            FakeContent.Mode = FakeContentMode.UpdateAvailable;
            var service = Launch();
            var check = Run(service.CheckAsync());
            Assert.IsTrue(check.Value.CatalogUpdated);
            Assert.AreEqual(1000, check.Value.DownloadBytes);

            var downloaded = new List<string>();
            service.Downloaded += downloaded.Add;
            var progress = new List<DownloadProgress>();
            Assert.IsTrue(Run(service.DownloadAsync(Boot, progress.Add)).IsSuccess);

            Assert.AreEqual(1000, progress[progress.Count - 1].DownloadedBytes);
            Assert.AreEqual(0, Run(service.GetDownloadSizeAsync(Boot)).Value);
            CollectionAssert.AreEqual(new[] { Boot }, downloaded);
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(PlatformEvents.Names.ContentDownloaded, _events[0].Name);
            Assert.AreEqual(Boot, _events[0].Parameters["label"]);
            Assert.AreEqual(1000L, _events[0].Parameters["bytes"]);
        }

        [Test]
        public void DownloadCut_ThenRetry_ResumesFromReceivedPart()
        {
            FakeContent.Mode = FakeContentMode.UpdateAvailable;
            FakeContent.FailDownloadOnce = true;
            var service = Launch();

            var first = Run(service.DownloadAsync(Chapter));
            Assert.AreEqual(ErrorKind.Network, first.Error.Kind);
            Assert.AreEqual(ContentErrors.Simulated, first.Error.SdkCode);
            var remaining = Run(service.GetDownloadSizeAsync(Chapter)).Value;
            Assert.That(remaining, Is.GreaterThan(0).And.LessThan(400));
            Assert.AreEqual(0, _events.Count, "끊긴 다운로드는 이벤트가 없다");

            var progress = new List<DownloadProgress>();
            Assert.IsTrue(Run(service.DownloadAsync(Chapter, progress.Add)).IsSuccess);
            Assert.AreEqual(400 - remaining, progress[0].DownloadedBytes, "받은 부분부터 잇는다");
            Assert.AreEqual(1, _events.Count);
        }

        [Test]
        public void OfflineWithCache_CheckFails_ButCachedStart()
        {
            FakeContent.Mode = FakeContentMode.OfflineWithCache;
            var service = Launch();
            var check = Run(service.CheckAsync());
            Assert.AreEqual(ErrorKind.Network, check.Error.Kind);
            Assert.IsTrue(Run(service.HasCachedAsync()));
        }

        [Test]
        public void OfflineFirstRun_NoCache()
        {
            FakeContent.Mode = FakeContentMode.OfflineFirstRun;
            var service = Launch();
            Assert.IsFalse(Run(service.CheckAsync()).IsSuccess);
            Assert.IsFalse(Run(service.HasCachedAsync()));
        }

        [Test]
        public void CatalogGuard_CommitsOnSuccess_RestoresOnFailure()
        {
            var guard = new RecordingGuard();
            PlatformContent.Configure(Boot, guard);

            FakeContent.Mode = FakeContentMode.UpToDate;
            Run(Launch().CheckAsync());
            FakeContent.Mode = FakeContentMode.OfflineFirstRun;
            Run(Launch().CheckAsync());

            CollectionAssert.AreEqual(new[] { "begin", "commit", "begin", "restore" }, guard.Calls);
        }

        [Test]
        public void ClearCache_BackToFirstRun()
        {
            FakeContent.Mode = FakeContentMode.UpdateAvailable;
            var service = Launch();
            Run(service.DownloadAsync(Chapter));
            Assert.AreEqual(0, Run(service.GetDownloadSizeAsync(Chapter)).Value);

            service.ClearCache(new[] { Chapter });
            Assert.AreEqual(400, Run(service.GetDownloadSizeAsync(Chapter)).Value);
        }

        [Test]
        public void Load_CountsUntilRelease()
        {
            FakeContent.Mode = FakeContentMode.UpToDate;
            FakeContent.Register("greeting", _asset);
            var service = Launch();

            var handle = Run(service.LoadAsync<TextAsset>("greeting"));
            Assert.AreEqual("hello", handle.Value.Asset.text);
            Assert.AreEqual(1, ContentCounters.LiveAssets);

            handle.Value.Release();
            handle.Value.Release();
            Assert.AreEqual(0, ContentCounters.LiveAssets, "두 번 불러도 한 번만 반환");
        }

        [Test]
        public void Load_Failure_DoesNotCount()
        {
            FakeContent.Mode = FakeContentMode.UpToDate;
            FakeContent.FailLoads = true;
            var result = Run(Launch().LoadAsync<TextAsset>("greeting"));
            Assert.AreEqual(ContentErrors.Simulated, result.Error.SdkCode);
            Assert.AreEqual(0, ContentCounters.TotalAcquired);
        }

        [Test]
        public void HandleSet_DisposeReleasesAll_AndLateResultIsReleased()
        {
            FakeContent.Mode = FakeContentMode.UpToDate;
            FakeContent.Register("greeting", _asset);
            var service = Launch();

            var set = service.CreateHandleSet("Test");
            Assert.AreSame(_asset, Run(set.LoadAsync<TextAsset>("greeting")));
            Assert.AreEqual(1, ContentCounters.LiveAssets);
            set.Dispose();
            Assert.AreEqual(0, ContentCounters.LiveAssets);

            // 결과가 늦게 오는 사이 화면이 닫힌 경우: 실제 지연으로 기다리는 제공사로 재현한다.
            var slow = new FakeContentProvider(new ProviderContext(ContentCategory.Id, FakeContentProvider.Id, null, new PlayerContext()));
            var pending = new AwaitableCompletionSource();
            slow.Delay = _ => pending.Awaitable;
            FakeContent.LoadDelaySeconds = 1f;
            var late = new ContentService(slow).CreateHandleSet("Late");
            var task = late.LoadAsync<TextAsset>("greeting").GetAwaiter();
            late.Dispose();
            pending.SetResult();

            Assert.IsTrue(task.IsCompleted);
            Assert.IsNull(task.GetResult());
            Assert.AreEqual(0, ContentCounters.LiveAssets);
            Assert.AreEqual(1, ContentCounters.StaleReleased);
        }

        [Test]
        public void Unsupported_AllCallsNotSupported()
        {
            IContentService service = new UnsupportedContentService();
            Assert.IsFalse(service.IsSupported);
            Assert.AreEqual(ErrorKind.NotSupported, Run(service.CheckAsync()).Error.Kind);
            Assert.IsFalse(Run(service.HasCachedAsync()));
            Assert.IsNull(Run(service.CreateHandleSet("x").LoadAsync<TextAsset>("greeting")));
        }

        private sealed class RecordingGuard : IContentCatalogGuard
        {
            public readonly List<string> Calls = new List<string>();

            public void BeginCheck() => Calls.Add("begin");

            public void Restore() => Calls.Add("restore");

            public void Commit() => Calls.Add("commit");
        }
    }
}