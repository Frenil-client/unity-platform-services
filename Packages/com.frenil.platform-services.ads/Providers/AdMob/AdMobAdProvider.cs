using System;
using System.Collections.Generic;
using GoogleMobileAds.Api;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Ads.AdMob
{
    /// <summary>
    /// Google Mobile Ads(AdMob) 보상형 광고 어댑터. GMA Unity 플러그인 11.x API 기준.
    /// SDK 콜백은 MainThread로 메인 스레드에 넘긴다 (RaiseAdEventsOnUnityMainThread는 11.x에서 사용 중단).
    /// 보상·닫힘 콜백 순서와 닫힘 누락은 RewardedShowTracker가 처리한다.
    /// 에디터에서는 플러그인이 대체 광고(Placeholder) 화면을 띄운다.
    /// </summary>
    public sealed class AdMobAdProvider : AdProviderBase
    {
        public static readonly string Id = "admob";

        private static bool s_sdkInitialized;

        private readonly AdMobSettings _settings;
        private readonly Dictionary<string, RewardedAd> _loaded = new Dictionary<string, RewardedAd>(StringComparer.Ordinal);
        private readonly HashSet<string> _loading = new HashSet<string>(StringComparer.Ordinal);

        [Preserve]
        public AdMobAdProvider(ProviderContext context)
            : base(context)
        {
            _settings = context.GetSettings<AdMobSettings>();
        }

        public override async Awaitable<Result> InitializeAsync()
        {
            if (_settings == null)
            {
                return Result.Fail(ErrorKind.NotSupported, "AdMobSettings is not linked in the profile.", ProviderId);
            }

            if (s_sdkInitialized) return Result.Success;

            var source = new AwaitableCompletionSource<Result>();
            MobileAds.Initialize(_ => MainThread.Post(() => source.TrySetResult(Result.Success)));
            var result = await source.Awaitable;
            s_sdkInitialized = result.IsSuccess;
            return result;
        }

        public override bool SupportsPlacement(string placement)
        {
            return _settings != null && _settings.ResolveAdUnitId(placement) != null;
        }

        /// <summary>CanShowAd는 불러온 광고가 만료되면 false가 된다. 그러면 서비스가 다시 불러온다.</summary>
        public override bool IsReady(string placement)
        {
            return _loaded.TryGetValue(placement, out var ad) && ad != null && ad.CanShowAd();
        }

        public override async Awaitable<Result> LoadAsync(string placement)
        {
            var adUnitId = _settings?.ResolveAdUnitId(placement);
            if (adUnitId == null)
            {
                return Result.Fail(ErrorKind.NotSupported, $"No AdMob ad unit for placement '{placement}'.", ProviderId);
            }

            if (IsReady(placement)) return Result.Success;
            if (!_loading.Add(placement))
            {
                return Result.Fail(ErrorKind.NotReady, $"AdMob is already loading '{placement}'.", ProviderId);
            }

            try
            {
                var source = new AwaitableCompletionSource<Result>();
                RewardedAd.Load(adUnitId, new AdRequest(), (ad, error) => MainThread.Post(() =>
                {
                    if (error != null || ad == null)
                    {
                        var message = error?.GetMessage() ?? "Unknown load error.";
                        var code = error?.GetCode().ToString();
                        source.TrySetResult(Result.Fail(ErrorKind.Sdk, message, ProviderId, code));
                        return;
                    }

                    if (_loaded.TryGetValue(placement, out var previous) && previous != null) previous.Destroy();
                    _loaded[placement] = ad;
                    source.TrySetResult(Result.Success);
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
            if (!_loaded.TryGetValue(placement, out var ad) || ad == null || !ad.CanShowAd())
            {
                return Result<AdProviderShowResult>.Fail(ErrorKind.NotReady, $"AdMob ad for '{placement}' is not loaded.", ProviderId);
            }

            // 한 광고 객체는 한 번만 표시한다. 다음 광고는 서비스가 다시 불러온다.
            _loaded.Remove(placement);

            var token = ad.GetResponseInfo()?.GetResponseId();
            var tracker = new RewardedShowTracker(ProviderId, token);
            ad.OnAdFullScreenContentFailed += error => tracker.OnFailed(error?.GetMessage(), error?.GetCode().ToString());
            ad.OnAdFullScreenContentClosed += tracker.OnClosed;

            try
            {
                ad.Show(_ => tracker.OnRewarded());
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
            s_sdkInitialized = false;
            ProviderRegistry.Register(AdsCategory.Id, Id, context => new AdMobAdProvider(context));
        }
    }
}
