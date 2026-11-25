using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frenil.PlatformServices.Content
{
    /// <summary>
    /// 리소스 서비스 구현. 모든 호출이 초기화를 먼저 확인하므로 PlatformServices.InitializeAsync 전에 불러도 된다.
    /// </summary>
    public sealed class ContentService : PlatformServiceBase, IContentService
    {
        private readonly ContentProviderBase _provider;

        public ContentService(ContentProviderBase provider)
            : base(new[] { provider.ProviderId })
        {
            _provider = provider;
        }

        public string BootLabel => PlatformContent.BootLabel;

        public event Action<string> Downloaded;

        protected override Awaitable<Result> OnInitializeAsync() => _provider.InitializeAsync();

        public async Awaitable<Result<ContentCheckResult>> CheckAsync()
        {
            var init = await InitializeAsync();
            if (!init.IsSuccess) return Result<ContentCheckResult>.Fail(init.Error);

            var guard = PlatformContent.CatalogGuard;
            guard?.BeginCheck();
            var catalog = await _provider.UpdateCatalogAsync();
            if (!catalog.IsSuccess)
            {
                guard?.Restore();
                return Result<ContentCheckResult>.Fail(catalog.Error);
            }

            guard?.Commit();
            if (string.IsNullOrEmpty(BootLabel)) return Result<ContentCheckResult>.Ok(new ContentCheckResult(0, catalog.Value));

            var size = await _provider.GetDownloadSizeAsync(BootLabel);
            return size.IsSuccess
                ? Result<ContentCheckResult>.Ok(new ContentCheckResult(size.Value, catalog.Value))
                : Result<ContentCheckResult>.Fail(size.Error);
        }

        public async Awaitable<bool> HasCachedAsync(string label = null)
        {
            var size = await GetDownloadSizeAsync(string.IsNullOrEmpty(label) ? BootLabel : label);
            return size.IsSuccess && size.Value == 0;
        }

        public async Awaitable<Result<long>> GetDownloadSizeAsync(string label)
        {
            var init = await InitializeAsync();
            if (!init.IsSuccess) return Result<long>.Fail(init.Error);
            if (string.IsNullOrEmpty(label)) return Result<long>.Ok(0);
            return await _provider.GetDownloadSizeAsync(label);
        }

        public async Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress = null)
        {
            var init = await InitializeAsync();
            if (!init.IsSuccess) return init;
            if (string.IsNullOrEmpty(label)) return Result.Success;

            long total = 0;
            var result = await _provider.DownloadAsync(label, p =>
            {
                total = p.TotalBytes;
                progress?.Invoke(p);
            });
            if (!result.IsSuccess) return result;

            PlatformEvents.Emit(ContentCategory.Id, PlatformEvents.Names.ContentDownloaded, new Dictionary<string, object>
            {
                { "label", label },
                { "provider", _provider.ProviderId },
                { "bytes", total },
            });
            Downloaded?.Invoke(label);
            return result;
        }

        public void ClearCache(IEnumerable<string> labels)
        {
            if (labels == null) return;
            _provider.ClearCache(new List<string>(labels));
        }

        public async Awaitable<Result<ContentHandle<T>>> LoadAsync<T>(string address) where T : Object
        {
            var init = await InitializeAsync();
            if (!init.IsSuccess) return Result<ContentHandle<T>>.Fail(init.Error);

            var loaded = await _provider.LoadAsync(address, typeof(T));
            if (!loaded.IsSuccess) return Result<ContentHandle<T>>.Fail(loaded.Error);

            var asset = loaded.Value;
            if (!(asset.Asset is T typed))
            {
                asset.Release();
                return Result<ContentHandle<T>>.Fail(new ServiceError(ErrorKind.Sdk, $"'{address}' is not a {typeof(T).Name}.", _provider.ProviderId, ContentErrors.NotFound));
            }

            ContentCounters.AssetAcquired();
            return Result<ContentHandle<T>>.Ok(new ContentHandle<T>(typed, asset.Release));
        }

        public ContentHandleSet CreateHandleSet(string owner) => new ContentHandleSet(this, owner);
    }

    internal sealed class UnsupportedContentService : UnsupportedServiceBase, IContentService
    {
        public UnsupportedContentService() : base(ContentCategory.Id)
        {
        }

        public string BootLabel => PlatformContent.BootLabel;

        public event Action<string> Downloaded
        {
            add { }
            remove { }
        }

        public Awaitable<Result<ContentCheckResult>> CheckAsync() => Completed(Result<ContentCheckResult>.Fail(NotSupportedResult().Error));

        public Awaitable<bool> HasCachedAsync(string label = null) => Completed(false);

        public Awaitable<Result<long>> GetDownloadSizeAsync(string label) => Completed(Result<long>.Fail(NotSupportedResult().Error));

        public Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress = null) => Completed(NotSupportedResult());

        public void ClearCache(IEnumerable<string> labels)
        {
        }

        public Awaitable<Result<ContentHandle<T>>> LoadAsync<T>(string address) where T : Object => Completed(Result<ContentHandle<T>>.Fail(NotSupportedResult().Error));

        public ContentHandleSet CreateHandleSet(string owner) => new ContentHandleSet(this, owner);
    }
}