using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using YandexMobileAds;
using YandexMobileAds.Base;

namespace Frenil.PlatformServices.Ads.Yandex
{
    /// <summary>
    /// Yandex Mobile Ads 보상형 광고 어댑터. Yandex Unity 플러그인 8.x API 기준.
    /// - 별도 초기화 단계가 없다. 불러오기 콜백은 플러그인이 메인 스레드로 넘기지만, 표시 콜백은 RewardedShowTracker로 다시 넘긴다.
    /// - 에디터에서는 플러그인이 더미 클라이언트를 써서 불러오기는 성공하고 표시 콜백은 오지 않는다.
    ///   그래서 에디터에서는 초기화에서 NotSupported로 빠지고, 다른 제공사가 계속 동작한다. 확인은 기기·에뮬레이터에서 한다.
    /// - 광고 응답 고유 값이 없어 SDK 값은 비워 둔다(시청 ID는 클라이언트 고유값으로 고유해진다).
    /// </summary>
    public sealed class YandexAdProvider : AdProviderBase
    {
        public static readonly string Id = "yandex";

        private readonly YandexAdsSettings _settings;
        private readonly Dictionary<string, RewardedAd> _loaded = new Dictionary<string, RewardedAd>(StringComparer.Ordinal);
        private readonly HashSet<string> _loading = new HashSet<string>(StringComparer.Ordinal);
        private RewardedAdLoader _loader;

        [Preserve]
        public YandexAdProvider(ProviderContext context)
            : base(context)
        {
            _settings = context.GetSettings<YandexAdsSettings>();
        }

        public override Awaitable<Result> InitializeAsync()
        {
            if (_settings == null)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported, "YandexAdsSettings is not linked in the profile.", ProviderId));
            }

#if UNITY_EDITOR
            return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported,
                "Yandex Mobile Ads does not show ads in the Unity Editor. Test on a device or emulator.", ProviderId));
#else
            return AwaitableUtil.Completed(Result.Success);
#endif
        }

        public override bool SupportsPlacement(string placement)
        {
            return _settings != null && _settings.ResolveAdUnitId(placement) != null;
        }

        public override bool IsReady(string placement)
        {
            return _loaded.TryGetValue(placement, out var ad) && ad != null;
        }

        public override async Awaitable<Result> LoadAsync(string placement)
        {
            var adUnitId = _settings?.ResolveAdUnitId(placement);
            if (adUnitId == null)
            {
                return Result.Fail(ErrorKind.NotSupported, $"No Yandex ad unit for placement '{placement}'.", ProviderId);
            }

            if (IsReady(placement)) return Result.Success;
            _loader ??= new RewardedAdLoader();
            if (!_loading.Add(placement))
            {
                return Result.Fail(ErrorKind.NotReady, $"Yandex is already loading '{placement}'.", ProviderId);
            }

            try
            {
                var source = new AwaitableCompletionSource<Result>();
                _loader.LoadAd(
                    new AdRequest(adUnitId),
                    ad => MainThread.Post(() =>
                    {
                        if (_loaded.TryGetValue(placement, out var previous) && previous != null) previous.Destroy();
                        _loaded[placement] = ad;
                        source.TrySetResult(Result.Success);
                    }),
                    error => MainThread.Post(() =>
                    {
                        source.TrySetResult(Result.Fail(ErrorKind.Sdk, error?.Message ?? "Unknown load error.", ProviderId));
                    }));

                return await source.Awaitable;
            }
            finally
            {
                _loading.Remove(placement);
            }
        }

        public override async Awaitable<Result<AdProviderShowResult>> ShowRewardedAsync(string placement)
        {
            if (!_loaded.TryGetValue(placement, out var ad) || ad == null)
            {
                return Result<AdProviderShowResult>.Fail(ErrorKind.NotReady, $"Yandex ad for '{placement}' is not loaded.", ProviderId);
            }

            // 한 광고 객체는 한 번만 표시한다. 다음 광고는 서비스가 다시 불러온다.
            _loaded.Remove(placement);

            var tracker = new RewardedShowTracker(ProviderId, null);
            ad.OnRewarded += (_, __) => tracker.OnRewarded();
            ad.OnAdDismissed += (_, __) => tracker.OnClosed();
            ad.OnAdFailedToShow += (_, args) => tracker.OnFailed(args?.Message, null);

            try
            {
                ad.Show();
                tracker.StartWatchdog();
                return await tracker.Completion;
            }
            finally
            {
                ad.Destroy();
            }
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AdsCategory.Id, Id, context => new YandexAdProvider(context));
        }
    }
}
