using System;
using System.Threading;
using Frenil.PlatformServices.Content;
using UnityEngine;

namespace LobbyFlow.Loading
{
    /// <summary>
    /// 리소스 카테고리로 미리보기 프리팹을 로드한다. 반환은 돌려준 <see cref="PreviewAsset"/> 의 Release 한 곳에서만 한다.
    /// 로드는 중간에 멈출 수 없으므로, 취소 요청을 받아도 완료를 기다린 뒤 반환하고 취소 예외를 던진다(SPEC 4.2).
    /// </summary>
    public sealed class ContentPreviewAssetLoader : IPreviewAssetLoader
    {
        public async Awaitable<PreviewAsset> LoadAsync(IPreviewSource source, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await LobbyServices.Resources.LoadAsync<GameObject>(source.PreviewAddress);
            if (!result.IsSuccess)
                throw new PreviewLoadException(source.PreviewKey, result.Error.Message);

            var handle = result.Value;
            if (cancellationToken.IsCancellationRequested)
            {
                handle.Release();
                throw new OperationCanceledException(cancellationToken);
            }

            return new PreviewAsset(source.PreviewKey, handle.Asset, handle.Release);
        }
    }
}