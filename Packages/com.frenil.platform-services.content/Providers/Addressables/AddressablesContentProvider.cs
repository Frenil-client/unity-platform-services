using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.Scripting;
using Object = UnityEngine.Object;

namespace Frenil.PlatformServices.Content.AddressablesProvider
{
    /// <summary>
    /// Addressables 제공사. 원격 카탈로그 확인, 라벨 다운로드, 로드를 Addressables로 한다.
    /// 모든 핸들은 결과를 읽은 직후 반환하고, 로드한 리소스는 돌려준 ContentAsset의 Release 한 곳에서 반환한다.
    /// Addressables 작업은 중간에 멈출 수 없으므로 끝날 때까지 기다린다.
    /// </summary>
    public sealed class AddressablesContentProvider : ContentProviderBase
    {
        public const string Id = "addressables";

        [Preserve]
        public AddressablesContentProvider(ProviderContext context)
            : base(context)
        {
        }

        public override Awaitable<Result> InitializeAsync() => AddressablesContentOps.InitializeAsync(ProviderId);

        public override Awaitable<Result<bool>> UpdateCatalogAsync() => AddressablesContentOps.UpdateCatalogAsync(ProviderId);

        public override Awaitable<Result<long>> GetDownloadSizeAsync(string label) => AddressablesContentOps.GetDownloadSizeAsync(label, ProviderId);

        public override Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress) => AddressablesContentOps.DownloadAsync(label, progress, ProviderId);

        public override void ClearCache(IReadOnlyList<string> labels) => AddressablesContentOps.ClearCache(labels);

        public override Awaitable<Result<ContentAsset>> LoadAsync(string address, Type type) => AddressablesContentOps.LoadAsync(address, type, ProviderId);

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => ProviderRegistry.Register(ContentCategory.Id, Id, context => new AddressablesContentProvider(context));
    }

    /// <summary>Addressables 호출 묶음. fake 제공사의 "실제 Addressables" 모드도 이것을 쓴다.</summary>
    public static class AddressablesContentOps
    {
        public static async Awaitable<Result> InitializeAsync(string providerId)
        {
            var handle = Addressables.InitializeAsync(false);
            var result = await CompleteAsync(handle, "초기화", providerId);
            return result.ToResult();
        }

        public static async Awaitable<Result<bool>> UpdateCatalogAsync(string providerId)
        {
            var catalogs = await CompleteAsync(Addressables.CheckForCatalogUpdates(false), "카탈로그 확인", providerId);
            if (!catalogs.IsSuccess) return Result<bool>.Fail(catalogs.Error);
            if (catalogs.Value == null || catalogs.Value.Count == 0) return Result<bool>.Ok(false);

            Debug.Log($"[Content] 카탈로그 변경 {catalogs.Value.Count}개, 갱신한다");
            var update = await CompleteAsync(Addressables.UpdateCatalogs(catalogs.Value, false), "카탈로그 갱신", providerId);
            return update.IsSuccess ? Result<bool>.Ok(true) : Result<bool>.Fail(update.Error);
        }

        public static Awaitable<Result<long>> GetDownloadSizeAsync(string label, string providerId) =>
            CompleteAsync(Addressables.GetDownloadSizeAsync(label), $"'{label}' 크기 계산", providerId);

        public static async Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress, string providerId)
        {
            var handle = Addressables.DownloadDependenciesAsync(label, false);
            try
            {
                while (!handle.IsDone)
                {
                    var status = handle.GetDownloadStatus();
                    progress?.Invoke(new DownloadProgress(status.DownloadedBytes, status.TotalBytes));
                    await Awaitable.NextFrameAsync();
                }

                if (handle.Status != AsyncOperationStatus.Succeeded)
                    return Result.Fail(ErrorKind.Network, $"'{label}' 다운로드 실패: {handle.OperationException?.Message}", providerId);

                var final = handle.GetDownloadStatus();
                progress?.Invoke(new DownloadProgress(final.TotalBytes, final.TotalBytes));
                return Result.Success;
            }
            finally
            {
                Addressables.Release(handle);
            }
        }

        public static void ClearCache(IReadOnlyList<string> labels)
        {
            // 지금 로드돼 있는 번들은 지워지지 않는다. 쓰는 화면을 모두 닫고 부른다.
            Addressables.ClearDependencyCacheAsync(new List<string>(labels), true);
        }

        public static async Awaitable<Result<ContentAsset>> LoadAsync(string address, Type type, string providerId)
        {
            AsyncOperationHandle handle;
            try
            {
                handle = type == typeof(GameObject) ? Addressables.LoadAssetAsync<GameObject>(address)
                    : type == typeof(TextAsset) ? Addressables.LoadAssetAsync<TextAsset>(address)
                    : type == typeof(Sprite) ? Addressables.LoadAssetAsync<Sprite>(address)
                    : type == typeof(Texture2D) ? Addressables.LoadAssetAsync<Texture2D>(address)
                    // 나머지(오디오 등)는 주 에셋으로 읽는다. 오디오 모듈이 없는 프로젝트도 컴파일되게 타입을 직접 쓰지 않는다.
                    : (AsyncOperationHandle)Addressables.LoadAssetAsync<Object>(address);
            }
            catch (Exception e)
            {
                return Result<ContentAsset>.Fail(ErrorKind.Sdk, $"'{address}' 로드 시작 실패: {e.Message}", providerId, ContentErrors.NotFound);
            }

            while (!handle.IsDone)
                await Awaitable.NextFrameAsync();

            if (handle.Status != AsyncOperationStatus.Succeeded || !(handle.Result is Object asset) || asset == null)
            {
                var reason = handle.OperationException?.Message ?? "알 수 없는 오류";
                Addressables.Release(handle);
                return Result<ContentAsset>.Fail(ErrorKind.Sdk, $"'{address}' 로드 실패: {reason}", providerId, ContentErrors.NotFound);
            }

            return Result<ContentAsset>.Ok(new ContentAsset(asset, () => Addressables.Release(handle)));
        }

        /// <summary>완료를 기다려 결과를 꺼내고 핸들을 반환한다. 실패하면 Network.</summary>
        private static async Awaitable<Result<T>> CompleteAsync<T>(AsyncOperationHandle<T> handle, string step, string providerId)
        {
            try
            {
                while (!handle.IsDone)
                    await Awaitable.NextFrameAsync();

                return handle.Status == AsyncOperationStatus.Succeeded
                    ? Result<T>.Ok(handle.Result)
                    : Result<T>.Fail(ErrorKind.Network, $"{step} 실패: {handle.OperationException?.Message}", providerId);
            }
            finally
            {
                if (handle.IsValid()) Addressables.Release(handle);
            }
        }
    }
}