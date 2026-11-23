using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>결제 카테고리를 공통 패키지에 알린다. 플랫폼마다 스토어가 하나라 단일 제공사다.</summary>
    public sealed class PurchaseModule : ICategoryModule
    {
        public string CategoryId => PurchaseCategory.Id;

        public Type ServiceType => typeof(IPurchaseService);

        public CompositionMode Mode => CompositionMode.Single;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            if (!(providers[0] is PurchaseProviderBase provider))
            {
                throw new InvalidOperationException($"Provider '{providers[0].ProviderId}' is not a {nameof(PurchaseProviderBase)}.");
            }

            return new PurchaseService(provider);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedPurchaseService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new PurchaseModule());
    }

    /// <summary>결제 단축 진입점과 서버 연결.</summary>
    public static class PlatformPurchase
    {
        public static IPurchaseService Service => PlatformServices.Get<IPurchaseService>();

        /// <summary>게임 서버의 결제 API. Configure 전이면 null이고, 구매는 NotSupported로 실패한다.</summary>
        public static IPurchaseBackend Backend { get; private set; }

        /// <summary>미지급 대기열 저장소. 비우면 persistentDataPath의 파일.</summary>
        public static IPendingPurchaseStore Store { get; private set; }

        /// <summary>서비스 초기화 전에 부른다. 저장소는 초기화 때 읽는다.</summary>
        public static void Configure(IPurchaseBackend backend, IPendingPurchaseStore store = null)
        {
            Backend = backend;
            Store = store;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Backend = null;
            Store = null;
        }
    }
}
