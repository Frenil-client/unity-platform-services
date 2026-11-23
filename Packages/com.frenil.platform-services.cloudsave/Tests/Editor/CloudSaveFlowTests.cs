using System;
using System.Collections.Generic;
using Frenil.PlatformServices.CloudSave.Fake;
using Frenil.PlatformServices.CloudSave.LocalFile;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.CloudSave.Tests
{
    /// <summary>
    /// 저장 흐름 (SPEC 6.5, 8장). 사본은 메모리 저장소, 클라우드는 가짜 제공사. 서비스를 다시 만들면 앱 재시작이다.
    /// </summary>
    public sealed class CloudSaveFlowTests
    {
        private const string Slot = "main";

        private MemorySlotStore _disk;
        private PlayerContext _player;
        private SaveFormat _format;
        private DateTime _now;
        private string _device;
        private List<string> _warnings;

        [SetUp]
        public void SetUp()
        {
            FakeCloud.Clear();
            _disk = new MemorySlotStore();
            _player = new PlayerContext();
            _player.SetPlayerId("player-1");
            _format = new SaveFormat(1);
            _now = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc);
            _device = "device-a";
            _warnings = new List<string>();
        }

        [TearDown]
        public void TearDown() => FakeCloud.Clear();

        private CloudSaveService Launch(bool cloud = true, Action<FakeCloudSaveProvider> configure = null, ISlotStore store = null)
        {
            var context = new ProviderContext(CloudSaveCategory.Id, cloud ? FakeCloudSaveProvider.Id : LocalFileCloudSaveProvider.Id, null, _player);
            CloudSaveProviderBase provider;
            if (cloud)
            {
                var fake = new FakeCloudSaveProvider(context) { Delay = AwaitableUtil.ImmediateDelay };
                configure?.Invoke(fake);
                provider = fake;
            }
            else
            {
                provider = new LocalFileCloudSaveProvider(context);
            }

            var service = new CloudSaveService(provider, new CloudSaveDependencies
            {
                Format = () => _format,
                Store = () => store ?? _disk,
                Player = () => _player,
                Now = () => _now = _now.AddSeconds(1),
                DeviceId = () => _device,
                Delay = AwaitableUtil.ImmediateDelay,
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

        private static SaveData Load(CloudSaveService service)
        {
            var result = Run(service.LoadAsync(Slot));
            Assert.IsTrue(result.IsSuccess, result.ToString());
            return result.Value;
        }

        private static SaveWriteResult Save(CloudSaveService service, string payload)
        {
            var result = Run(service.SaveAsync(Slot, payload));
            Assert.IsTrue(result.IsSuccess, result.ToString());
            return result.Value;
        }

        // ---------------------------------------------------------------- 기기 저장

        [Test]
        public void LocalFile_SaveLoad_RevisionGoesUp()
        {
            var service = Launch(cloud: false);
            Assert.IsNull(Load(service), "첫 실행은 저장 없음");

            Assert.AreEqual(1, Save(service, "gems=10").Revision);
            var second = Save(service, "gems=20");
            Assert.AreEqual(2, second.Revision);
            Assert.IsFalse(second.Uploaded);

            var restarted = Launch(cloud: false);
            var data = Load(restarted);
            Assert.AreEqual("gems=20", data.Payload);
            Assert.AreEqual(SaveSource.Local, data.Source);
            Assert.AreEqual(0, restarted.PendingUploadCount);
        }

        [Test]
        public void Corrupted_UsesBackup_AndRepairs()
        {
            var service = Launch(cloud: false);
            Save(service, "gems=10");
            Save(service, "gems=20");
            _disk.Corrupt("player-1", Slot, "half written garbage");

            var data = Load(Launch(cloud: false));

            Assert.AreEqual("gems=10", data.Payload, "바로 전 저장(백업)");
            Assert.AreEqual(1, _warnings.FindAll(w => w.Contains("corrupted")).Count);
            Assert.IsTrue(SaveEnvelope.Deserialize(_disk.ReadMain("player-1", Slot)).IsIntact, "본 파일을 고쳤다");
        }

        [Test]
        public void Corrupted_NoBackup_Fails()
        {
            _disk.Corrupt("player-1", Slot, "garbage");
            var result = Run(Launch(cloud: false).LoadAsync(Slot));
            Assert.AreEqual("SAVE_CORRUPT", result.Error.SdkCode);
        }

        [Test]
        public void PerPlayer_Separated()
        {
            var service = Launch(cloud: false);
            Save(service, "a-data");

            _player.SetPlayerId("player-2");
            Assert.IsNull(Load(service), "다른 계정 저장을 보지 않는다");
            Save(service, "b-data");

            _player.SetPlayerId("player-1");
            Assert.AreEqual("a-data", Load(service).Payload);
        }

        // ---------------------------------------------------------------- 클라우드

        [Test]
        public void Cloud_Save_Uploads_NewDeviceGetsIt()
        {
            var service = Launch();
            Assert.IsTrue(Save(service, "gems=30").Uploaded);

            // 새 기기: 사본이 비어 있다.
            _device = "device-b";
            var other = Launch(store: new MemorySlotStore());
            var data = Load(other);
            Assert.AreEqual("gems=30", data.Payload);
            Assert.AreEqual(SaveSource.Cloud, data.Source);
            Assert.AreEqual("device-a", data.DeviceId);
        }

        [Test]
        public void Cloud_OfflineSave_LocalOnly_UploadedOnNextLaunch()
        {
            var service = Launch(configure: c => c.Offline = true);
            var saved = Save(service, "gems=40");
            Assert.IsFalse(saved.Uploaded);
            Assert.AreEqual(1, service.PendingUploadCount);
            Assert.IsNull(FakeCloud.Peek("player-1", Slot));

            var data = Load(service);
            Assert.IsTrue(data.Offline);
            Assert.AreEqual("gems=40", data.Payload, "오프라인이면 사본을 쓴다");

            var online = Launch();
            Assert.AreEqual(0, online.PendingUploadCount, "초기화 뒤 동기화로 올렸다");
            Assert.AreEqual(1, SaveEnvelope.Deserialize(FakeCloud.Peek("player-1", Slot)).Revision);
        }

        [Test]
        public void Cloud_WriteFails_RetriedBySync()
        {
            var service = Launch(configure: c => c.FailWrite = true);
            Assert.IsFalse(Save(service, "gems=50").Uploaded);

            FakeCloudSaveProvider.Latest.FailWrite = false;
            Assert.AreEqual(1, Run(service.SyncAsync()));
            Assert.AreEqual(0, service.PendingUploadCount);
        }

        [Test]
        public void Cloud_Hang_TimesOut_UsesLocal()
        {
            var service = Launch(cloud: true);
            Save(service, "gems=60");
            FakeCloudSaveProvider.Latest.Hang = true;

            var data = Load(service);
            Assert.IsTrue(data.Offline);
            Assert.AreEqual("gems=60", data.Payload);
        }

        [Test]
        public void OtherDeviceNewer_LoadUsesCloud()
        {
            var service = Launch();
            Save(service, "gems=10");
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "gems=999", 1);

            var changed = new List<string>();
            service.SlotChanged += changed.Add;
            var data = Load(service);

            Assert.AreEqual("gems=999", data.Payload);
            Assert.AreEqual(SaveSource.Cloud, data.Source);
            Assert.AreEqual(2, data.Revision);
            Assert.AreEqual(new[] { Slot }, changed.ToArray());
            Assert.AreEqual("gems=999", SaveEnvelope.Deserialize(_disk.ReadMain("player-1", Slot)).Payload, "사본도 바꿨다");
        }

        [Test]
        public void OtherDeviceNewer_SaveRefused_UntilLoaded()
        {
            var service = Launch();
            Save(service, "gems=10");
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "gems=999", 1);

            var refused = Run(service.SaveAsync(Slot, "gems=11"));
            Assert.AreEqual("SAVE_CONFLICT", refused.Error.SdkCode);
            Assert.AreEqual("gems=999", SaveEnvelope.Deserialize(FakeCloud.Peek("player-1", Slot)).Payload, "덮어쓰지 않았다");

            Load(service);
            Assert.AreEqual(3, Save(service, "gems=1000").Revision);
        }

        [Test]
        public void SameRevisionDifferent_AsksUser_KeepLocal()
        {
            var service = Launch(configure: c => c.Offline = true);
            Save(service, "mine");                                                     // 사본 rev 1, 못 올림
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "theirs", 1); // 클라우드 rev 1, 다른 내용

            SaveConflict asked = null;
            var online = Launch();
            online.ConflictHandler = c =>
            {
                asked = c;
                return AwaitableUtil.Completed(ConflictChoice.KeepLocal);
            };
            var data = Load(online);

            Assert.IsNotNull(asked);
            Assert.AreEqual("mine", asked.Local.Payload);
            Assert.AreEqual("theirs", asked.Cloud.Payload);
            Assert.AreEqual("mine", data.Payload);
            var cloud = SaveEnvelope.Deserialize(FakeCloud.Peek("player-1", Slot));
            Assert.AreEqual("mine", cloud.Payload);
            Assert.AreEqual(2, cloud.Revision, "다시 묻지 않도록 새 버전으로 올렸다");
            Assert.AreEqual(0, online.PendingUploadCount);
        }

        [Test]
        public void SameRevisionDifferent_UseCloud()
        {
            Save(Launch(configure: c => c.Offline = true), "mine");
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "theirs", 1);

            var online = Launch();
            online.ConflictHandler = _ => AwaitableUtil.Completed(ConflictChoice.UseCloud);

            Assert.AreEqual("theirs", Load(online).Payload);
            Assert.AreEqual(0, online.PendingUploadCount);
        }

        [Test]
        public void Conflict_NoHandler_LaterSaveWins()
        {
            Save(Launch(configure: c => c.Offline = true), "mine");
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "theirs", 1); // DateTime.UtcNow: 테스트 시계(2026-11-23 08:00)보다 늦다

            var data = Load(Launch());
            Assert.AreEqual("theirs", data.Payload);
            Assert.AreEqual(1, _warnings.FindAll(w => w.Contains("no handler")).Count);
        }

        [Test]
        public void CloudSaveOfOtherPlayer_Ignored()
        {
            var service = Launch();
            FakeCloud.WriteFromOtherDevice("player-1", "player-9", Slot, "not yours", 5);

            Assert.IsNull(Load(service));
            Assert.AreEqual(1, Save(service, "mine").Revision);
        }

        // ---------------------------------------------------------------- 형식

        [Test]
        public void OldFormat_Migrated_NextSaveWritesCurrent()
        {
            Save(Launch(), "gems=10");
            _format = new SaveFormat(2).AddMigration(1, s => s.Replace("gems=", "{\"gems\":") + "}");

            var service = Launch();
            var data = Load(service);
            Assert.AreEqual("{\"gems\":10}", data.Payload);
            Assert.AreEqual(1, data.StoredFormatVersion);
            Assert.AreEqual(1, data.MigratedSteps);

            Save(service, data.Payload);
            Assert.AreEqual(2, SaveEnvelope.Deserialize(FakeCloud.Peek("player-1", Slot)).FormatVersion);
        }

        [Test]
        public void FutureFormat_NotRead()
        {
            FakeCloud.WriteFromOtherDevice("player-1", "player-1", Slot, "from v3", 1, formatVersion: 3);

            var result = Run(Launch().LoadAsync(Slot));
            Assert.AreEqual(ErrorKind.NotSupported, result.Error.Kind);
            Assert.AreEqual("SAVE_FUTURE_FORMAT", result.Error.SdkCode);
        }

        [Test]
        public void Delete_RemovesBoth()
        {
            var service = Launch();
            Save(service, "x");
            Assert.IsTrue(Run(service.DeleteAsync(Slot)).IsSuccess);
            Assert.IsNull(FakeCloud.Peek("player-1", Slot));
            Assert.IsNull(Load(service));
        }
    }
}
