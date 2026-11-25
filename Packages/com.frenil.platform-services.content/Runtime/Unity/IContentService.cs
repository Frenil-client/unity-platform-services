using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frenil.PlatformServices.Content
{
    /// <summary>
    /// 리소스 서비스 (SPEC 6.7). 원격 카탈로그 확인, 라벨 단위 다운로드(끊기면 이어 받기), 받아 둔 리소스로 오프라인 시작, 리소스 로드와 반환.
    /// 다른 카테고리와 달리 <see cref="PlatformServices.InitializeAsync"/> 전에 불러도 된다. 첫 호출이 이 서비스만 먼저 초기화한다
    /// (시작 패치를 로그인보다 먼저 하는 게임을 위해서다).
    /// </summary>
    public interface IContentService : IPlatformService
    {
        /// <summary>시작할 때 받아야 하는 리소스의 라벨(PlatformContent.Configure).</summary>
        string BootLabel { get; }

        /// <summary>원격 카탈로그를 확인·갱신하고 시작 라벨의 남은 크기를 계산한다. 서버에 닿지 못하면 Network.</summary>
        Awaitable<Result<ContentCheckResult>> CheckAsync();

        /// <summary>라벨(비우면 시작 라벨)을 다 받아 두어 오프라인으로 시작할 수 있는지. 확인하지 못하면 false.</summary>
        Awaitable<bool> HasCachedAsync(string label = null);

        Awaitable<Result<long>> GetDownloadSizeAsync(string label);

        /// <summary>라벨을 받는다. 끊기면 Network이고, 다시 부르면 받은 부분부터 잇는다. 끝나면 content_downloaded를 내보낸다.</summary>
        Awaitable<Result> DownloadAsync(string label, Action<DownloadProgress> progress = null);

        void ClearCache(IEnumerable<string> labels);

        /// <summary>리소스 하나를 로드한다. 돌려받은 핸들의 Release 한 곳에서만 반환한다.</summary>
        Awaitable<Result<ContentHandle<T>>> LoadAsync<T>(string address) where T : Object;

        /// <summary>화면 하나가 쓰는 리소스 묶음. 화면이 사라질 때 Dispose 한 번으로 모두 반환한다.</summary>
        ContentHandleSet CreateHandleSet(string owner);

        /// <summary>라벨을 끝까지 받았다.</summary>
        event Action<string> Downloaded;
    }
}