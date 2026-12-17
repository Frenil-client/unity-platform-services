using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>테스트가 시간, 저장소, 기기 ID를 바꾼다.</summary>
    internal sealed class CloudSaveDependencies
    {
        public Func<SaveFormat> Format = () => PlatformCloudSave.Format;
        public Func<ISlotStore> Store = () => PlatformCloudSave.Store;
        public Func<IPlayerContext> Player = () => PlatformServices.Player;
        public Func<DateTime> Now = () => DateTime.UtcNow;
        public Func<string> DeviceId = CloudSaveDevice.GetOrCreate;
        public Func<float, Awaitable> Delay = AwaitableUtil.RealtimeDelay;
        public float RemoteTimeoutSeconds = 10f;

        public Action<string> LogWarning = message =>
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices.CloudSave] {message}");
        };
    }

    /// <summary>
    /// 저장 흐름 (SPEC 6.5). 사본(ISlotStore)과 클라우드 제공사 두 곳을 비교한다.
    /// - 저장: 사본에 쓰고(이전 파일은 백업) 업로드 대기 표시 → 클라우드에 올리면 표시를 지운다.
    /// - 불러오기: 사본(깨졌으면 백업)과 클라우드를 읽고 충돌 규칙으로 고른다. 클라우드가 새로우면 사본을 바꾼다.
    /// - 형식: 이전 형식은 변환해서 돌려주고, 미래 형식은 읽지 않는다.
    /// 사용자마다 따로 저장하고, 다른 사용자 저장은 쓰지 않는다. 같은 서비스의 작업은 한 번에 하나씩 한다.
    /// </summary>
    internal sealed class CloudSaveService : PlatformServiceBase, ICloudSaveService
    {
        private const string Guest = "_guest";

        private readonly CloudSaveProviderBase _provider;
        private readonly CloudSaveDependencies _deps;
        private ISlotStore _store;
        private SaveFormat _format;
        private bool _busy;

        public CloudSaveService(CloudSaveProviderBase provider, CloudSaveDependencies deps = null)
            : base(new[] { provider.ProviderId })
        {
            _provider = provider;
            _deps = deps ?? new CloudSaveDependencies();
        }

        public bool IsCloud => _provider.IsRemote;

        public Func<SaveConflict, Awaitable<ConflictChoice>> ConflictHandler { get; set; }

        public event Action<string> SlotChanged;

        public int PendingUploadCount => _store == null || !IsCloud ? 0 : SafeDirty(PlayerKey).Count;

        private string PlayerKey => _deps.Player()?.PlayerId ?? Guest;

        private string PlayerId => _deps.Player()?.PlayerId;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _store = _deps.Store() ?? new FileSlotStore();
            _format = _deps.Format() ?? new SaveFormat(1);

            Result init;
            try
            {
                init = await _provider.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                init = Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }

            return init;
        }

        /// <summary>지난 실행에서 못 올린 저장을 올린다. 실패해도 초기화는 성공이다(다음 동기화 때 다시).</summary>
        protected override void OnReady()
        {
            if (IsCloud && SafeDirty(PlayerKey).Count > 0) _ = SyncAsync();
        }

        // ------------------------------------------------------------ 불러오기

        public async Awaitable<Result<SaveData>> LoadAsync(string slot)
        {
            if (State != ServiceState.Ready) return Result<SaveData>.Fail(ErrorKind.NotReady, "Cloud save is not initialized.", _provider.ProviderId);
            if (string.IsNullOrWhiteSpace(slot)) return Result<SaveData>.Fail(ErrorKind.Sdk, "Slot name is empty.", _provider.ProviderId, "SAVE_SLOT");

            await EnterAsync();
            try
            {
                return await LoadLockedAsync(slot);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Awaitable<Result<SaveData>> LoadLockedAsync(string slot)
        {
            var player = PlayerKey;
            var local = ReadLocal(player, slot, out var localBroken, out var readError);
            if (readError != null) return Result<SaveData>.Fail(ErrorKind.Sdk, "Cannot read the local save: " + readError.Message, _provider.ProviderId, "SAVE_IO");
            var fromBackup = localBroken && local != null;

            SaveEnvelope cloud = null;
            var offline = false;
            if (IsCloud)
            {
                var read = await ReadCloudAsync(player, slot);
                if (read.IsSuccess) cloud = read.Value;
                else offline = true;
            }

            if (local == null && cloud == null)
            {
                if (localBroken && !offline) return Result<SaveData>.Fail(ErrorKind.Sdk, "Save file is corrupted and no backup or cloud copy exists.", _provider.ProviderId, "SAVE_CORRUPT");
                if (localBroken) return Result<SaveData>.Fail(ErrorKind.Network, "Save file is corrupted and the cloud is unreachable.", _provider.ProviderId, "SAVE_CORRUPT");
                return Result<SaveData>.Ok(null);
            }

            var decision = SaveConflictRule.Decide(local, cloud);
            if (decision == SaveDecision.AskUser)
            {
                var choice = await AskAsync(new SaveConflict(slot, local, cloud));
                decision = choice == ConflictChoice.UseCloud ? SaveDecision.UseCloud : SaveDecision.UseLocal;
                if (decision == SaveDecision.UseLocal)
                {
                    // 같은 버전이라 그대로 두면 다음에도 묻는다. 로컬 내용을 새 버전으로 다시 저장해 클라우드를 앞선다.
                    var resaved = new SaveEnvelope(local.FormatVersion, SaveConflictRule.NextRevision(local, cloud), _deps.Now(), _deps.DeviceId(), PlayerId, local.Payload);
                    // 못 쓴 버전을 고른 것으로 치면 기기에 없는 버전이 클라우드에 올라간다.
                    if (!TryWriteLocal(player, slot, resaved, localBroken))
                        return Result<SaveData>.Fail(ErrorKind.Sdk, "Cannot write the local save after the conflict choice.", _provider.ProviderId, "SAVE_IO");
                    localBroken = false;
                    local = resaved;
                }
            }

            SaveEnvelope chosen;
            SaveSource source;
            switch (decision)
            {
                case SaveDecision.UseCloud:
                    chosen = cloud;
                    source = SaveSource.Cloud;
                    TryWriteLocal(player, slot, cloud, localBroken);
                    SafeSetDirty(player, slot, false);
                    break;
                default:
                    chosen = local ?? cloud;
                    source = local != null ? SaveSource.Local : SaveSource.Cloud;
                    // 사본이 깨져 백업을 읽었으면 본 파일을 고친다.
                    if (localBroken && local != null) TryWriteLocal(player, slot, local, mainBroken: true);
                    break;
            }

            // 로컬이 앞서 있으면(오프라인 저장, 충돌에서 로컬 선택) 이어서 올린다.
            if (IsCloud && !offline && decision == SaveDecision.UseLocal && local != null)
            {
                var upload = await WriteCloudAsync(player, slot, local);
                SafeSetDirty(player, slot, !upload.IsSuccess);
            }

            var migrated = _format.Migrate(chosen.FormatVersion, chosen.Payload);
            switch (migrated.Status)
            {
                case MigrationStatus.FutureFormat:
                    return Result<SaveData>.Fail(ErrorKind.NotSupported, migrated.Message, _provider.ProviderId, "SAVE_FUTURE_FORMAT");
                case MigrationStatus.MissingStep:
                case MigrationStatus.Failed:
                    return Result<SaveData>.Fail(ErrorKind.Sdk, migrated.Message, _provider.ProviderId, "SAVE_MIGRATION");
            }

            if (source == SaveSource.Cloud) RaiseChanged(slot);
            return Result<SaveData>.Ok(new SaveData(slot, chosen, migrated.Payload, source, migrated.Steps, offline, fromBackup && source == SaveSource.Local));
        }

        private async Awaitable<ConflictChoice> AskAsync(SaveConflict conflict)
        {
            var handler = ConflictHandler;
            if (handler != null)
            {
                try
                {
                    return await handler(conflict);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            var choice = conflict.Cloud.SavedAtUtc > conflict.Local.SavedAtUtc ? ConflictChoice.UseCloud : ConflictChoice.KeepLocal;
            _deps.LogWarning($"Save conflict on '{conflict.Slot}' with no handler. Using the later save ({choice}).");
            return choice;
        }

        // ------------------------------------------------------------ 저장

        public async Awaitable<Result<SaveWriteResult>> SaveAsync(string slot, string payload)
        {
            if (State != ServiceState.Ready) return Result<SaveWriteResult>.Fail(ErrorKind.NotReady, "Cloud save is not initialized.", _provider.ProviderId);
            if (string.IsNullOrWhiteSpace(slot)) return Result<SaveWriteResult>.Fail(ErrorKind.Sdk, "Slot name is empty.", _provider.ProviderId, "SAVE_SLOT");

            await EnterAsync();
            try
            {
                return await SaveLockedAsync(slot, payload);
            }
            finally
            {
                _busy = false;
            }
        }

        private async Awaitable<Result<SaveWriteResult>> SaveLockedAsync(string slot, string payload)
        {
            var player = PlayerKey;
            var local = ReadLocal(player, slot, out var localBroken, out var readError);
            // 본 파일을 못 읽었을 뿐 깨졌는지 모른다. 이대로 쓰면 백업 기준 버전으로 최신 저장을 덮는다.
            if (readError != null) return Result<SaveWriteResult>.Fail(ErrorKind.Sdk, "Cannot read the local save: " + readError.Message, _provider.ProviderId, "SAVE_IO");

            SaveEnvelope cloud = null;
            var reachable = false;
            if (IsCloud)
            {
                var read = await ReadCloudAsync(player, slot);
                reachable = read.IsSuccess;
                if (reachable) cloud = read.Value;

                // 이 기기가 모르는 다른 기기 저장이 클라우드에 있다. 덮어쓰면 그 진행이 사라진다.
                if (cloud != null && (local == null || cloud.Revision > local.Revision) && !cloud.SameContent(local))
                {
                    return Result<SaveWriteResult>.Fail(ErrorKind.NotReady,
                        $"The cloud has a newer save (rev {cloud.Revision}) from another device. Load first.", _provider.ProviderId, "SAVE_CONFLICT");
                }
            }

            var envelope = new SaveEnvelope(_format.CurrentVersion, SaveConflictRule.NextRevision(local, cloud), _deps.Now(), _deps.DeviceId(), PlayerId, payload);
            try
            {
                WriteLocal(player, slot, envelope, localBroken);
                if (IsCloud) _store.SetDirty(player, slot, true);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result<SaveWriteResult>.Fail(ErrorKind.Sdk, "Cannot write the local save: " + e.Message, _provider.ProviderId, "SAVE_IO");
            }

            RaiseChanged(slot);

            var uploaded = false;
            if (IsCloud && reachable)
            {
                var upload = await WriteCloudAsync(player, slot, envelope);
                uploaded = upload.IsSuccess;
                if (uploaded) SafeSetDirty(player, slot, false);
                else _deps.LogWarning($"Upload of '{slot}' failed, will retry on sync: {upload.Error}");
            }

            return Result<SaveWriteResult>.Ok(new SaveWriteResult(slot, envelope.Revision, uploaded));
        }

        public async Awaitable<Result> DeleteAsync(string slot)
        {
            if (State != ServiceState.Ready) return Result.Fail(ErrorKind.NotReady, "Cloud save is not initialized.", _provider.ProviderId);

            await EnterAsync();
            try
            {
                var player = PlayerKey;
                if (IsCloud)
                {
                    var remote = await WithTimeout(SafeCall(() => _provider.DeleteAsync(player, slot)));
                    if (!remote.IsSuccess) return remote;
                }

                _store.Delete(player, slot);
                RaiseChanged(slot);
                return Result.Success;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId, "SAVE_IO");
            }
            finally
            {
                _busy = false;
            }
        }

        // ------------------------------------------------------------ 동기화

        public async Awaitable<int> SyncAsync()
        {
            if (State != ServiceState.Ready || !IsCloud) return 0;

            await EnterAsync();
            try
            {
                var player = PlayerKey;
                var uploaded = 0;
                foreach (var slot in SafeDirty(player))
                {
                    var local = ReadLocal(player, slot, out _, out var readError);
                    if (readError != null) continue; // 못 읽었으면 올릴 표시를 지우지 않는다. 다음 동기화 때 다시.
                    if (local == null)
                    {
                        SafeSetDirty(player, slot, false);
                        continue;
                    }

                    var read = await ReadCloudAsync(player, slot);
                    if (!read.IsSuccess) break;

                    // 다른 기기가 그사이 더 새로 저장했으면 올리지 않는다. 다음 불러오기에서 충돌 규칙으로 고른다.
                    var decision = SaveConflictRule.Decide(local, read.Value);
                    if (decision == SaveDecision.Same)
                    {
                        SafeSetDirty(player, slot, false);
                        continue;
                    }

                    if (decision != SaveDecision.UseLocal) continue;

                    var upload = await WriteCloudAsync(player, slot, local);
                    if (!upload.IsSuccess) break;
                    SafeSetDirty(player, slot, false);
                    uploaded++;
                }

                return uploaded;
            }
            finally
            {
                _busy = false;
            }
        }

        // ------------------------------------------------------------ 내부

        /// <summary>같은 서비스의 저장 작업은 한 번에 하나씩. 앞 작업이 끝날 때까지 프레임 단위로 기다린다.</summary>
        private async Awaitable EnterAsync()
        {
            while (_busy) await Awaitable.NextFrameAsync();
            _busy = true;
        }

        /// <summary>사본을 읽는다. 본 파일이 깨졌으면 백업을 읽는다. 다른 사용자 저장은 쓰지 않는다.</summary>
        private SaveEnvelope ReadLocal(string player, string slot, out bool broken, out Exception readError)
        {
            broken = false;
            readError = null;
            string main, backup = null;
            try
            {
                main = _store.ReadMain(player, slot);
            }
            catch (Exception e)
            {
                // 잠금 같은 일시적 실패를 손상으로 보면 성한 최신 저장 위에 백업을 덮는다. 아무것도 쓰지 않고 실패로 돌려준다.
                Debug.LogException(e);
                readError = e;
                return null;
            }

            var envelope = Usable(SaveEnvelope.Deserialize(main));
            if (envelope != null) return envelope;
            if (main != null) broken = true;
            if (!broken) return null;

            try
            {
                backup = _store.ReadBackup(player, slot);
            }
            catch (Exception e)
            {
                // 백업을 못 읽은 것도 "백업 없음"과 다르다. 이대로 저장하면 백업 진행을 버린 새 저장이 된다.
                Debug.LogException(e);
                readError = e;
                return null;
            }

            var fallback = Usable(SaveEnvelope.Deserialize(backup));
            if (fallback != null) _deps.LogWarning($"Save '{slot}' was corrupted. Using the backup (rev {fallback.Revision}).");
            return fallback;
        }

        private SaveEnvelope Usable(SaveEnvelope envelope)
        {
            if (envelope == null || !envelope.IsIntact) return null;
            var player = PlayerId;
            if (!string.IsNullOrEmpty(envelope.PlayerId) && player != null && envelope.PlayerId != player) return null;
            return envelope;
        }

        /// <summary>본 파일이 깨졌으면 백업을 그대로 두고 본 파일만 바꾼다. 아니면 지금 본 파일이 백업이 된다.</summary>
        private void WriteLocal(string player, string slot, SaveEnvelope envelope, bool mainBroken)
        {
            if (mainBroken) _store.Repair(player, slot, envelope.Serialize());
            else _store.Write(player, slot, envelope.Serialize());
        }

        /// <summary>
        /// 불러오기 중 사본 갱신. 쓰는 내용은 이미 기기나 클라우드에 있는 성한 저장 그대로라, 실패해도 잃는 진행이 없다.
        /// 그래서 불러오기는 성공시키고 다음 저장이 다시 쓴다(본 파일이 깨진 채면 저장이 Repair로 고친다).
        /// </summary>
        private bool TryWriteLocal(string player, string slot, SaveEnvelope envelope, bool mainBroken)
        {
            try
            {
                WriteLocal(player, slot, envelope, mainBroken);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _deps.LogWarning($"Could not update the local copy of '{slot}': {e.Message}");
                return false;
            }
        }

        /// <summary>클라우드 저장. 없으면 성공에 null, 깨졌거나 다른 사용자 것이면 성공에 null(없는 것으로 본다).</summary>
        private async Awaitable<Result<SaveEnvelope>> ReadCloudAsync(string player, string slot)
        {
            var read = await WithTimeout(SafeCall(() => _provider.ReadAsync(player, slot)));
            if (!read.IsSuccess)
            {
                _deps.LogWarning($"Cloud read of '{slot}' failed: {read.Error}");
                return Result<SaveEnvelope>.Fail(read.Error);
            }

            var envelope = SaveEnvelope.Deserialize(read.Value);
            if (read.Value != null && Usable(envelope) == null) _deps.LogWarning($"Cloud save '{slot}' is corrupted or belongs to another player. Ignored.");
            return Result<SaveEnvelope>.Ok(Usable(envelope));
        }

        private Awaitable<Result> WriteCloudAsync(string player, string slot, SaveEnvelope envelope) =>
            WithTimeout(SafeCall(() => _provider.WriteAsync(player, slot, envelope.Serialize())));

        private Awaitable<Result<T>> WithTimeout<T>(Awaitable<Result<T>> task)
        {
            var seconds = _deps.RemoteTimeoutSeconds;
            return AwaitableUtil.WithTimeout(task, seconds,
                () => Result<T>.Fail(ErrorKind.Network, $"Cloud save timed out after {seconds:0.#}s.", _provider.ProviderId), _deps.Delay);
        }

        private Awaitable<Result> WithTimeout(Awaitable<Result> task)
        {
            var seconds = _deps.RemoteTimeoutSeconds;
            return AwaitableUtil.WithTimeout(task, seconds,
                () => Result.Fail(ErrorKind.Network, $"Cloud save timed out after {seconds:0.#}s.", _provider.ProviderId), _deps.Delay);
        }

        private Awaitable<T> SafeCall<T>(Func<Awaitable<T>> call)
        {
            try
            {
                return call();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return AwaitableUtil.Never<T>();
            }
        }

        private IReadOnlyList<string> SafeDirty(string player)
        {
            try
            {
                return _store.DirtySlots(player);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Array.Empty<string>();
            }
        }

        private void SafeSetDirty(string player, string slot, bool dirty)
        {
            try
            {
                _store.SetDirty(player, slot, dirty);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void RaiseChanged(string slot)
        {
            try
            {
                SlotChanged?.Invoke(slot);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    internal sealed class UnsupportedCloudSaveService : UnsupportedServiceBase, ICloudSaveService
    {
        public UnsupportedCloudSaveService() : base(CloudSaveCategory.Id)
        {
        }

        public bool IsCloud => false;

        public int PendingUploadCount => 0;

        public Func<SaveConflict, Awaitable<ConflictChoice>> ConflictHandler { get; set; }

        public event Action<string> SlotChanged
        {
            add { }
            remove { }
        }

        public Awaitable<Result<SaveData>> LoadAsync(string slot) => Completed(Result<SaveData>.Fail(NotSupportedResult().Error));

        public Awaitable<Result<SaveWriteResult>> SaveAsync(string slot, string payload) => Completed(Result<SaveWriteResult>.Fail(NotSupportedResult().Error));

        public Awaitable<Result> DeleteAsync(string slot) => Completed(NotSupportedResult());

        public Awaitable<int> SyncAsync() => Completed(0);
    }
}
