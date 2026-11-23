using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Analytics
{
    /// <summary>분석 카테고리를 공통 패키지에 알린다. 여러 제공사로 동시에 보낸다.</summary>
    public sealed class AnalyticsModule : ICategoryModule
    {
        public string CategoryId => AnalyticsCategory.Id;

        public Type ServiceType => typeof(IAnalyticsService);

        public CompositionMode Mode => CompositionMode.Broadcast;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            var list = new List<AnalyticsProviderBase>(providers.Count);
            foreach (var provider in providers)
            {
                if (provider is AnalyticsProviderBase analytics) list.Add(analytics);
                else throw new InvalidOperationException($"Provider '{provider.ProviderId}' is not an {nameof(AnalyticsProviderBase)}.");
            }

            return new AnalyticsService(list);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedAnalyticsService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new AnalyticsModule());
    }

    /// <summary>분석 단축 진입점과 스키마 연결.</summary>
    public static class PlatformAnalytics
    {
        public static IAnalyticsService Service => PlatformServices.Get<IAnalyticsService>();

        /// <summary>게임의 이벤트 정의. Configure 전이면 null이고, 서비스는 패키지 공통 이벤트(로그인, 광고 보상, 구매)만 받는다.</summary>
        public static AnalyticsSchema Schema { get; private set; }

        /// <summary>수집 동의 저장소. 비우면 persistentDataPath의 파일.</summary>
        public static IConsentStore ConsentStore { get; private set; }

        /// <summary>서비스 초기화 전에 부른다.</summary>
        public static void Configure(AnalyticsSchema schema, IConsentStore consentStore = null)
        {
            Schema = schema;
            ConsentStore = consentStore;
        }

        /// <summary>스키마 에셋으로 연결한다.</summary>
        public static void Configure(AnalyticsSchemaAsset schema, IConsentStore consentStore = null)
        {
            Configure(schema != null ? schema.ToSchema() : null, consentStore);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Schema = null;
            ConsentStore = null;
        }
    }
}
