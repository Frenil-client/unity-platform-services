using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frenil.PlatformServices.Content
{
    public static class ContentCategory
    {
        public static readonly string Id = "content";
    }

    /// <summary>제공사가 로드한 리소스 하나와 그 반환 방법. 서비스가 받아 핸들로 감싼다.</summary>
    public sealed class ContentAsset
    {
        public ContentAsset(Object asset, Action release)
        {
            Asset = asset;
            Release = release ?? (() => { });
        }

        public Object Asset { get; }

        public Action Release { get; }
    }

    /// <summary>
    /// 카탈로그 확인 앞뒤에 끼우는 처리. 원격 주소의 일부(예: CCD 배지)를 확인할 때만 바꾸고,
    /// 확인이 실패하면 받아 둔 카탈로그에 맞게 되돌리는 데 쓴다.
    /// </summary>
    public interface IContentCatalogGuard
    {
        void BeginCheck();

        void Restore();

        void Commit();
    }

    /// <summary>
    /// 리소스 제공사 어댑터의 기반. 서비스가 초기화 확인, 이벤트, 보유 수 기록을 끝낸 뒤 부른다.
    /// 네트워크 실패는 ErrorKind.Network, 없는 주소는 Sdk(CONTENT_NOT_FOUND).
    /// </summary>
    public abstract class ContentProviderBase : IProvider
    {
        protected ContentProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>원격 카탈로그 변경을 확인하고 있으면 갱신한다. 갱신했으면 true.</summary>
        public abstract Awaitable<Result<bool>> UpdateCatalogAsync();

        /// <summary>라벨이 가리키는 리소스 중 아직 받지 않은 크기.</summary>
        public abstract Awaitable<Result<long>> GetDownloadSizeAsync(string label);

        /// <summary>라벨이 가리키는 리소스를 받는다. 끝까지 받은 번들은 다음 시도에서 다시 받지 않는다.</summary>
        public abstract Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress);

        /// <summary>받은 리소스를 지워 첫 실행 상태로 되돌린다. 지금 로드된 것은 지워지지 않는다.</summary>
        public abstract void ClearCache(IReadOnlyList<string> labels);

        public abstract Awaitable<Result<ContentAsset>> LoadAsync(string address, Type type);
    }
}