using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frenil.PlatformServices.Content
{
    /// <summary>로드한 리소스 하나. Release는 한 번만 실제로 반환한다.</summary>
    public sealed class ContentHandle<T> where T : Object
    {
        private readonly Action _release;

        internal ContentHandle(T asset, Action release)
        {
            Asset = asset;
            _release = release;
        }

        public T Asset { get; }

        public bool IsReleased { get; private set; }

        public void Release()
        {
            if (IsReleased) return;
            IsReleased = true;
            _release?.Invoke();
            ContentCounters.AssetReleased();
        }
    }

    /// <summary>
    /// 화면 하나가 쓰는 리소스 묶음(초상, 아이콘, BGM 등). 화면이 소유하고 화면이 사라질 때 Dispose 한다.
    /// 완료된 것은 Dispose 때 반환하고, 진행 중인 것은 도착하는 즉시 반환한다. 반환된 뒤 도착한 결과는 null로 돌려준다.
    /// </summary>
    public sealed class ContentHandleSet : IDisposable
    {
        private readonly IContentService _service;
        private readonly List<Action> _releases = new List<Action>();
        private readonly string _owner;
        private bool _disposed;

        public ContentHandleSet(IContentService service, string owner)
        {
            _service = service;
            _owner = owner;
        }

        public bool IsDisposed => _disposed;

        /// <summary>로드에 실패했거나 기다리는 동안 Dispose 됐으면 null.</summary>
        public async Awaitable<T> LoadAsync<T>(string address) where T : Object
        {
            if (_disposed || string.IsNullOrEmpty(address) || _service == null) return null;

            var result = await _service.LoadAsync<T>(address);
            if (!result.IsSuccess)
            {
                if (result.Error.Kind != ErrorKind.NotSupported)
                    Debug.LogWarning($"[Content] {_owner} 리소스 로드 실패 '{address}': {result.Error}");
                return null;
            }

            var handle = result.Value;
            if (_disposed)
            {
                handle.Release();
                ContentCounters.StaleResultReleased();
                return null;
            }

            _releases.Add(handle.Release);
            return handle.Asset;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            foreach (var release in _releases) release();
            _releases.Clear();
        }
    }

    /// <summary>
    /// 소유자가 가진 리소스와 생성 인스턴스 수. 화면 열고 닫기, 씬 왕복을 반복한 뒤 시작 값으로 돌아오는지 확인하는 용도다.
    /// 프로세스 메모리가 아니라 소유권을 가진 객체 수만 센다. 서비스 로드는 스스로 기록하고, 직접 만드는 인스턴스는 Created/Destroyed를 부른다.
    /// </summary>
    public static class ContentCounters
    {
        public static int LiveAssets { get; private set; }

        public static int LiveInstances { get; private set; }

        public static int TotalAcquired { get; private set; }

        public static int StaleReleased { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => ResetForTests();

        public static void ResetForTests()
        {
            LiveAssets = 0;
            LiveInstances = 0;
            TotalAcquired = 0;
            StaleReleased = 0;
        }

        public static void AssetAcquired()
        {
            LiveAssets++;
            TotalAcquired++;
        }

        public static void AssetReleased()
        {
            LiveAssets--;
            if (LiveAssets < 0) Debug.LogError($"[Content] 리소스 보유 수가 음수가 됐다: {LiveAssets}");
        }

        public static void InstanceCreated() => LiveInstances++;

        public static void InstanceDestroyed()
        {
            LiveInstances--;
            if (LiveInstances < 0) Debug.LogError($"[Content] 인스턴스 수가 음수가 됐다: {LiveInstances}");
        }

        /// <summary>요청이 무효가 된 뒤 도착해 반영하지 않고 반환한 결과.</summary>
        public static void StaleResultReleased() => StaleReleased++;
    }
}