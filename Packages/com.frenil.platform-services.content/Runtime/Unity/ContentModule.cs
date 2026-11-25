using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Frenil.PlatformServices.Content.Tests.Editor")]

namespace Frenil.PlatformServices.Content
{
    /// <summary>리소스 카테고리를 공통 패키지에 알린다. 리소스 시스템은 하나만 쓰므로 단일 제공사.</summary>
    public sealed class ContentModule : ICategoryModule
    {
        public string CategoryId => ContentCategory.Id;

        public Type ServiceType => typeof(IContentService);

        public CompositionMode Mode => CompositionMode.Single;

        /// <summary>계정보다 먼저다. 시작 패치를 로그인 전에 하는 게임은 첫 호출로 이 서비스만 먼저 초기화한다.</summary>
        public InitPhase Phase => InitPhase.Vendors;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            if (!(providers[0] is ContentProviderBase provider))
            {
                throw new InvalidOperationException($"Provider '{providers[0].ProviderId}' is not a {nameof(ContentProviderBase)}.");
            }

            return new ContentService(provider);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedContentService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new ContentModule());
    }

    /// <summary>리소스 단축 진입점과 시작 라벨 연결.</summary>
    public static class PlatformContent
    {
        public static IContentService Service => PlatformServices.Get<IContentService>();

        /// <summary>시작할 때 받아야 하는 리소스의 라벨. 비우면 시작 패치가 없다(CheckAsync가 0을 돌려준다).</summary>
        public static string BootLabel { get; private set; }

        /// <summary>카탈로그 확인 앞뒤 처리(예: CCD 배지 적용과 되돌리기). 없으면 null.</summary>
        public static IContentCatalogGuard CatalogGuard { get; private set; }

        /// <summary>서비스를 처음 쓰기 전에 부른다.</summary>
        public static void Configure(string bootLabel, IContentCatalogGuard catalogGuard = null)
        {
            BootLabel = bootLabel;
            CatalogGuard = catalogGuard;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            BootLabel = null;
            CatalogGuard = null;
        }
    }
}