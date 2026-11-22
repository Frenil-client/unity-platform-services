using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>여러 광고 제공사를 우선순위 대체로 묶는다 (SPEC 6.3).</summary>
    internal sealed class AdService : PlatformServiceBase, IAdService
    {
        private readonly List<AdProviderBase> _providers;
        private readonly List<AdProviderBase> _active = new List<AdProviderBase>();
        private readonly List<string> _activeIds = new List<string>();
        private readonly HashSet<(AdProviderBase provider, string placement)> _loading =
            new HashSet<(AdProviderBase, string)>();

        private readonly float _loadTimeoutSeconds;
        private readonly Func<float, Awaitable> _delay;
        private bool _showing;

        public AdService(IReadOnlyList<AdProviderBase> providers, float loadTimeoutSeconds, Func<float, Awaitable> delay = null)
            : base(null)
        {
            _providers = new List<AdProviderBase>(providers);
            _loadTimeoutSeconds = loadTimeoutSeconds;
            _delay = delay ?? AwaitableUtil.RealtimeDelay;
        }

        public override IReadOnlyList<string> ActiveProviders => _activeIds;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _active.Clear();
            _activeIds.Clear();

            var running = new List<(AdProviderBase provider, Awaitable<Result> task)>(_providers.Count);
            foreach (var provider in _providers) running.Add((provider, StartSafe(provider, null)));

            ServiceError firstError = null;
            foreach (var (provider, task) in running)
            {
                var result = await AwaitSafe(provider, task);
                if (result.IsSuccess)
                {
                    _active.Add(provider);
                    _activeIds.Add(provider.ProviderId);
                }
                else
                {
                    firstError ??= result.Error;
                    LogWarning($"Provider '{provider.ProviderId}' failed to initialize: {result.Error}");
                }
            }

            if (_active.Count > 0) return Result.Success;
            return Result.Fail(firstError ?? new ServiceError(ErrorKind.Sdk, "No ad provider initialized."));
        }

        public bool IsReady(string placement)
        {
            if (State != ServiceState.Ready) return false;
            foreach (var provider in _active)
            {
                if (provider.SupportsPlacement(placement) && provider.IsReady(placement)) return true;
            }

            return false;
        }

        public IReadOnlyList<AdProviderStatus> GetProviderStatuses(string placement)
        {
            var list = new List<AdProviderStatus>(_providers.Count);
            foreach (var provider in _providers)
            {
                var initialized = _active.Contains(provider);
                var hasPlacement = initialized && provider.SupportsPlacement(placement);
                list.Add(new AdProviderStatus(provider.ProviderId, initialized, hasPlacement,
                    hasPlacement && provider.IsReady(placement)));
            }

            return list;
        }

        public async Awaitable<Result> LoadAsync(string placement)
        {
            if (State != ServiceState.Ready) return NotInitialized();

            var candidates = Candidates(placement);
            if (candidates.Count == 0) return NoPlacement(placement);

            var anyReady = false;
            var running = new List<(AdProviderBase provider, Awaitable<Result> task)>();
            foreach (var provider in candidates)
            {
                if (provider.IsReady(placement)) anyReady = true;
                else if (!_loading.Contains((provider, placement))) running.Add((provider, LoadTrackedAsync(provider, placement)));
            }

            ServiceError lastError = null;
            foreach (var (provider, task) in running)
            {
                var result = await AwaitSafe(provider, task);
                if (result.IsSuccess) anyReady = true;
                else lastError = result.Error;
            }

            if (anyReady) return Result.Success;
            return Result.Fail(lastError ?? new ServiceError(ErrorKind.NotReady, $"No ad loaded for '{placement}'."));
        }

        public async Awaitable<Result<AdShowResult>> ShowRewardedAsync(string placement)
        {
            if (State != ServiceState.Ready) return Result<AdShowResult>.Fail(NotInitialized().Error);

            // 버튼 연타 등으로 표시가 겹치면 광고가 두 번 뜰 수 있다. 진행 중이면 거절한다.
            if (_showing)
            {
                return Result<AdShowResult>.Fail(ErrorKind.NotReady, "Another rewarded ad is being shown.");
            }

            var candidates = Candidates(placement);
            if (candidates.Count == 0) return Result<AdShowResult>.Fail(NoPlacement(placement).Error);

            _showing = true;
            try
            {
                return await ShowWithFallbackAsync(placement, candidates);
            }
            finally
            {
                _showing = false;
            }
        }

        private async Awaitable<Result<AdShowResult>> ShowWithFallbackAsync(string placement, List<AdProviderBase> candidates)
        {
            var tried = new HashSet<int>();
            var triedIds = new List<string>();
            var ready = new List<bool>(candidates.Count);
            ServiceError lastError = null;

            // 이번 요청은 시작 때 준비돼 있던 제공사만 고른다.
            // 준비되지 않은 제공사(불러온 광고가 만료된 경우 포함)는 다음 요청을 위해 다시 불러 둔다.
            var eligible = new List<bool>(candidates.Count);
            foreach (var provider in candidates) eligible.Add(provider.IsReady(placement));
            for (var i = 0; i < candidates.Count; i++)
            {
                if (!eligible[i]) _ = ReloadAsync(candidates[i], placement);
            }

            while (true)
            {
                ready.Clear();
                for (var i = 0; i < candidates.Count; i++) ready.Add(eligible[i] && candidates[i].IsReady(placement));

                var index = AdPriority.PickNext(ready, tried);
                if (index < 0) break;

                tried.Add(index);
                var chosen = candidates[index];
                triedIds.Add(chosen.ProviderId);

                Result<AdProviderShowResult> shown;
                try
                {
                    shown = await chosen.ShowRewardedAsync(placement);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    shown = Result<AdProviderShowResult>.Fail(ErrorKind.Sdk, e.Message, chosen.ProviderId);
                }

                // 표시했든 실패했든 이 제공사는 다음 광고를 다시 불러 둔다.
                _ = ReloadAsync(chosen, placement);

                if (shown.IsSuccess)
                {
                    var value = shown.Value;
                    var watchId = AdWatchId.Create(chosen.ProviderId, value.SdkToken, Guid.NewGuid().ToString("N"));
                    return Result<AdShowResult>.Ok(
                        new AdShowResult(placement, chosen.ProviderId, value.Outcome, watchId, triedIds));
                }

                lastError = shown.Error;
                LogWarning($"Provider '{chosen.ProviderId}' failed to show '{placement}': {shown.Error}");
            }

            if (lastError == null)
            {
                return Result<AdShowResult>.Fail(ErrorKind.NotReady, $"No ad is ready for '{placement}'.");
            }

            return Result<AdShowResult>.Fail(new ServiceError(
                ErrorKind.Sdk,
                $"All ready providers failed to show '{placement}' (tried: {string.Join(", ", triedIds)}). Last: {lastError.Message}",
                lastError.ProviderId,
                lastError.SdkCode));
        }

        private List<AdProviderBase> Candidates(string placement)
        {
            var list = new List<AdProviderBase>(_active.Count);
            foreach (var provider in _active)
            {
                if (provider.SupportsPlacement(placement)) list.Add(provider);
            }

            return list;
        }

        /// <summary>제공사 불러오기에 시간 제한을 걸고, 같은 제공사·위치를 동시에 두 번 불러오지 않게 표시한다.</summary>
        private async Awaitable<Result> LoadTrackedAsync(AdProviderBase provider, string placement)
        {
            var key = (provider, placement);
            _loading.Add(key);
            try
            {
                var timeout = _loadTimeoutSeconds;
                return await AwaitableUtil.WithTimeout(
                    StartSafe(provider, placement),
                    timeout,
                    () => Result.Fail(ErrorKind.Network, $"Load timed out after {timeout:0.#}s.", provider.ProviderId),
                    _delay);
            }
            finally
            {
                _loading.Remove(key);
            }
        }

        private async Awaitable ReloadAsync(AdProviderBase provider, string placement)
        {
            if (_loading.Contains((provider, placement))) return;
            var result = await AwaitSafe(provider, LoadTrackedAsync(provider, placement));
            if (!result.IsSuccess) LogWarning($"Provider '{provider.ProviderId}' failed to reload '{placement}': {result.Error}");
        }

        private static Awaitable<Result> StartSafe(AdProviderBase provider, string placement)
        {
            try
            {
                return placement == null ? provider.InitializeAsync() : provider.LoadAsync(placement);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId));
            }
        }

        private static async Awaitable<Result> AwaitSafe(AdProviderBase provider, Awaitable<Result> task)
        {
            try
            {
                return await task;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId);
            }
        }

        private static Result NotInitialized()
        {
            return Result.Fail(ErrorKind.NotReady, "Ad service is not initialized.");
        }

        private static Result NoPlacement(string placement)
        {
            return Result.Fail(ErrorKind.NotSupported, $"No active ad provider has placement '{placement}'.");
        }

        private static void LogWarning(string message)
        {
            if (Debug.isDebugBuild) Debug.LogWarning($"[PlatformServices.Ads] {message}");
        }
    }

    internal sealed class UnsupportedAdService : UnsupportedServiceBase, IAdService
    {
        public UnsupportedAdService() : base(AdsCategory.Id)
        {
        }

        public bool IsReady(string placement) => false;

        public IReadOnlyList<AdProviderStatus> GetProviderStatuses(string placement) => Array.Empty<AdProviderStatus>();

        public Awaitable<Result> LoadAsync(string placement) => Completed(NotSupportedResult());

        public Awaitable<Result<AdShowResult>> ShowRewardedAsync(string placement)
        {
            return Completed(Result<AdShowResult>.Fail(NotSupportedResult().Error));
        }
    }
}
