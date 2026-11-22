using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>광고 카테고리를 공통 패키지에 알린다.</summary>
    public sealed class AdsModule : ICategoryModule
    {
        public string CategoryId => AdsCategory.Id;

        public Type ServiceType => typeof(IAdService);

        public CompositionMode Mode => CompositionMode.Priority;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            var adProviders = new List<AdProviderBase>(providers.Count);
            foreach (var provider in providers)
            {
                if (provider is AdProviderBase ad) adProviders.Add(ad);
                else throw new InvalidOperationException($"Provider '{provider.ProviderId}' is not an {nameof(AdProviderBase)}.");
            }

            return new AdService(adProviders);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedAdService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new AdsModule());
    }

    /// <summary>광고 서비스 단축 진입점.</summary>
    public static class PlatformAds
    {
        public static IAdService Service => PlatformServices.Get<IAdService>();
    }
}
