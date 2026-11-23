using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Achievements
{
    internal sealed class AchievementDependencies
    {
        public Func<IReadOnlyList<AchievementDefinition>> Definitions = () => PlatformAchievements.Definitions;
        public Func<IAchievementStore> Store = () => PlatformAchievements.Store;
        public Func<IPlayerContext> Player = () => PlatformServices.Player;
        public Func<float, Awaitable> Delay = AwaitableUtil.RealtimeDelay;
        public float TimeoutSeconds = 10f;
        public bool AllowReset = Debug.isDebugBuild;

        public Action<string> LogWarning = message =>
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices.Achievements] {message}");
        };
    }

    /// <summary>
    /// 업적 흐름 (SPEC 6.6): 정의 확인 → 기기 기록(진행도는 줄지 않음, 달성은 한 번) → 저장 → 플랫폼 반영.
    /// 반영하지 못하면 대기로 남기고 초기화와 동기화 때 다시 보낸다. 초기화 때 플랫폼 상태를 받아 다른 기기 달성을 합친다.
    /// 기록은 사용자마다 따로 두고, 사용자가 바뀌면 그 사용자의 기록을 다시 읽는다.
    /// </summary>
    internal sealed class AchievementService : PlatformServiceBase, IAchievementService, IDisposable
    {
        private const string Guest = "_guest";
        private static readonly IReadOnlyList<AchievementState> s_empty = new AchievementState[0];

        private readonly AchievementProviderBase _provider;
        private readonly AchievementDependencies _deps;
        private AchievementLedger _ledger;
        private IAchievementStore _store;
        private IPlayerContext _player;
        private string _playerKey;
        private bool _busy;

        public AchievementService(AchievementProviderBase provider, AchievementDependencies deps = null)
            : base(new[] { provider.ProviderId })
        {
            _provider = provider;
            _deps = deps ?? new AchievementDependencies();
        }

        public event Action<AchievementState> Unlocked;

        public IReadOnlyList<AchievementState> All
        {
            get
            {
                if (_ledger == null) return s_empty;
                var list = new List<AchievementState>(_ledger.Ids.Count);
                foreach (var id in _ledger.Ids) list.Add(_ledger.Get(id));
                return list;
            }
        }

        public int PendingCount => _ledger?.PendingCount ?? 0;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _store = _deps.Store() ?? new FileAchievementStore();
            _player = _deps.Player();
            LoadLedger();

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

            if (!init.IsSuccess) return init;

            await FetchAndMergeAsync();
            if (_player != null) _player.PlayerIdChanged += OnPlayerIdChanged;
            return Result.Success;
        }

        protected override void OnReady()
        {
            if (PendingCount > 0) _ = SyncAsync();
        }

        public void Dispose()
        {
            if (_player != null) _player.PlayerIdChanged -= OnPlayerIdChanged;
            _player = null;
        }

        public Awaitable<Result<AchievementState>> UnlockAsync(string id) => RecordAsync(id, ledger => ledger.Unlock(id));

        public Awaitable<Result<AchievementState>> ReportProgressAsync(string id, int progress) => RecordAsync(id, ledger => ledger.Report(id, progress));

        public Awaitable<Result<AchievementState>> IncrementAsync(string id, int delta = 1) => RecordAsync(id, ledger => ledger.Increment(id, delta));

        private async Awaitable<Result<AchievementState>> RecordAsync(string id, Func<AchievementLedger, LedgerChange> record)
        {
            if (State != ServiceState.Ready) return Result<AchievementState>.Fail(ErrorKind.NotReady, "Achievements are not initialized.", _provider.ProviderId);
            if (!_ledger.Contains(id)) return Result<AchievementState>.Fail(ErrorKind.Sdk, $"Achievement '{id}' is not defined.", _provider.ProviderId, "ACH_UNKNOWN");

            await EnterAsync();
            try
            {
                var ledger = _ledger;
                var change = record(ledger);
                if (change == LedgerChange.None) return Result<AchievementState>.Ok(ledger.Get(id));

                Save();
                if (change == LedgerChange.Unlocked) RaiseUnlocked(ledger.Get(id));

                var sent = await SendAsync(ledger, id);
                if (!sent.IsSuccess) _deps.LogWarning($"Achievement '{id}' recorded on this device; platform update will be retried: {sent.Error}");
                return Result<AchievementState>.Ok(ledger.Get(id));
            }
            finally
            {
                _busy = false;
            }
        }

        public async Awaitable<int> SyncAsync()
        {
            if (State != ServiceState.Ready || _ledger.PendingCount == 0) return 0;

            await EnterAsync();
            try
            {
                var ledger = _ledger;
                var sent = 0;
                foreach (var id in ledger.Ids)
                {
                    if (!ledger.Get(id).Pending) continue;
                    var result = await SendAsync(ledger, id);
                    if (!result.IsSuccess) break;
                    sent++;
                }

                return sent;
            }
            finally
            {
                _busy = false;
            }
        }

        public async Awaitable<Result> ResetAllAsync()
        {
            if (!_deps.AllowReset) return Result.Fail(ErrorKind.NotSupported, "Resetting achievements is only allowed in development builds.", _provider.ProviderId);
            if (State != ServiceState.Ready) return Result.Fail(ErrorKind.NotReady, "Achievements are not initialized.", _provider.ProviderId);

            await EnterAsync();
            try
            {
                var result = await WithTimeout(_provider.ResetAllAsync());
                if (!result.IsSuccess) return result;
                _ledger.ResetAll();
                Save();
                return Result.Success;
            }
            finally
            {
                _busy = false;
            }
        }

        // ------------------------------------------------------------ 내부

        private async Awaitable<Result> SendAsync(AchievementLedger ledger, string id)
        {
            var state = ledger.Get(id);
            var definition = ledger.Definition(id);
            Result result;
            try
            {
                result = await WithTimeout(_provider.SetProgressAsync(definition.PlatformId, state.Progress, state.Target));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                result = Result.Fail(ErrorKind.Sdk, e.Message, _provider.ProviderId);
            }

            // 기다리는 사이 사용자가 바뀌었으면 그 기록은 이미 저장돼 있다. 지금 기록에만 표시한다.
            if (result.IsSuccess && ReferenceEquals(ledger, _ledger))
            {
                ledger.MarkSynced(id);
                Save();
            }

            return result;
        }

        private async Awaitable FetchAndMergeAsync()
        {
            var ledger = _ledger;
            Result<IReadOnlyList<PlatformAchievement>> fetched;
            try
            {
                fetched = await WithTimeout(_provider.FetchAsync());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return;
            }

            if (!fetched.IsSuccess)
            {
                _deps.LogWarning($"Could not fetch achievements, using this device's record: {fetched.Error}");
                return;
            }

            if (!ReferenceEquals(ledger, _ledger)) return;

            var byPlatformId = new Dictionary<string, PlatformAchievement>(StringComparer.Ordinal);
            foreach (var item in fetched.Value) byPlatformId[item.PlatformId] = item;
            foreach (var id in ledger.Ids)
            {
                var platformId = ledger.Definition(id).PlatformId;
                if (byPlatformId.TryGetValue(platformId, out var remote)) ledger.Merge(id, remote.Progress, remote.Unlocked);
                else if (ledger.Get(id).Progress > 0) ledger.Merge(id, 0, false);
            }

            Save();
        }

        private void OnPlayerIdChanged(string playerId)
        {
            LoadLedger();
            _ = RefreshAfterSwitchAsync();
        }

        private async Awaitable RefreshAfterSwitchAsync()
        {
            await FetchAndMergeAsync();
            if (PendingCount > 0) await SyncAsync();
        }

        private void LoadLedger()
        {
            _playerKey = _player?.PlayerId ?? Guest;
            var ledger = new AchievementLedger(_deps.Definitions() ?? Array.Empty<AchievementDefinition>());
            try
            {
                ledger.Load(_store.Load(_playerKey));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            _ledger = ledger;
        }

        private void Save()
        {
            try
            {
                _store.Save(_playerKey, _ledger.Serialize());
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async Awaitable EnterAsync()
        {
            while (_busy) await Awaitable.NextFrameAsync();
            _busy = true;
        }

        private Awaitable<T> WithTimeout<T>(Awaitable<T> task) where T : struct
        {
            var seconds = _deps.TimeoutSeconds;
            return AwaitableUtil.WithTimeout(task, seconds, () => TimeoutResult<T>(seconds), _deps.Delay);
        }

        private T TimeoutResult<T>(float seconds)
        {
            var error = new ServiceError(ErrorKind.Network, $"Achievements timed out after {seconds:0.#}s.", _provider.ProviderId);
            if (typeof(T) == typeof(Result)) return (T)(object)Result.Fail(error);
            return (T)(object)Result<IReadOnlyList<PlatformAchievement>>.Fail(error);
        }

        private void RaiseUnlocked(AchievementState state)
        {
            try
            {
                Unlocked?.Invoke(state);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            PlatformEvents.Emit(AchievementsCategory.Id, PlatformEvents.Names.AchievementUnlocked, new Dictionary<string, object>
            {
                { "achievement_id", state.Id },
                { "provider", _provider.ProviderId },
            });
        }
    }

    internal sealed class UnsupportedAchievementService : UnsupportedServiceBase, IAchievementService
    {
        private static readonly IReadOnlyList<AchievementState> s_empty = new AchievementState[0];

        public UnsupportedAchievementService() : base(AchievementsCategory.Id)
        {
        }

        public IReadOnlyList<AchievementState> All => s_empty;

        public int PendingCount => 0;

        public event Action<AchievementState> Unlocked
        {
            add { }
            remove { }
        }

        public Awaitable<Result<AchievementState>> UnlockAsync(string id) => Completed(Result<AchievementState>.Fail(NotSupportedResult().Error));

        public Awaitable<Result<AchievementState>> ReportProgressAsync(string id, int progress) => Completed(Result<AchievementState>.Fail(NotSupportedResult().Error));

        public Awaitable<Result<AchievementState>> IncrementAsync(string id, int delta = 1) => Completed(Result<AchievementState>.Fail(NotSupportedResult().Error));

        public Awaitable<int> SyncAsync() => Completed(0);

        public Awaitable<Result> ResetAllAsync() => Completed(NotSupportedResult());
    }
}
