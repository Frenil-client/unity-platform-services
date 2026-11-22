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

        public AdService(IReadOnlyList<AdProviderBase> providers)
            : base(null)
        {
            _providers = new List<AdProviderBase>(providers);
        }

        public override IReadOnlyList<string> ActiveProviders => _activeIds;

        protected override async Awaitable<Result> OnInitializeAsync()
        {
            _active.Clear();
            _activeIds.Clear();

            var running = new List<(AdProviderBase provider, Awaitable<Result> task)>(_providers.Count);
            foreach (var provider in _providers) running.Add((provider, StartSafe(provider)));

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
                else running.Add((provider, StartSafe(provider, placement)));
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

            var candidates = Candidates(placement);
            if (candidates.Count == 0) return Result<AdShowResult>.Fail(NoPlacement(placement).Error);

            var tried = new HashSet<int>();
            var triedIds = new List<string>();
            var ready = new List<bool>(candidates.Count);
            ServiceError lastError = null;

            while (true)
            {
                ready.Clear();
                foreach (var provider in candidates) ready.Add(provider.IsReady(placement));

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
                    var watchId = AdWatchId.Create(chosen.ProviderId, value.SdkToken);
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

        private static async Awaitable ReloadAsync(AdProviderBase provider, string placement)
        {
            var result = await AwaitSafe(provider, StartSafe(provider, placement));
            if (!result.IsSuccess) LogWarning($"Provider '{provider.ProviderId}' failed to reload '{placement}': {result.Error}");
        }

        private static Awaitable<Result> StartSafe(AdProviderBase provider, string placement = null)
        {
            try
            {
                return placement == null ? provider.InitializeAsync() : provider.LoadAsync(placement);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                var source = new AwaitableCompletionSource<Result>();
                source.SetResult(Result.Fail(ErrorKind.Sdk, e.Message, provider.ProviderId));
                return source.Awaitable;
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

        public Awaitable<Result> LoadAsync(string placement) => Completed(NotSupportedResult());

        public Awaitable<Result<AdShowResult>> ShowRewardedAsync(string placement)
        {
            return Completed(Result<AdShowResult>.Fail(NotSupportedResult().Error));
        }
    }
}
