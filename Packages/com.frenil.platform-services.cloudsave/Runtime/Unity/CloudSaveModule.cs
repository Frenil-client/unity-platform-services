using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: InternalsVisibleTo("Frenil.PlatformServices.CloudSave.Tests.Editor")]

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>저장 카테고리를 공통 패키지에 알린다. 저장 원본이 둘이면 충돌 규칙이 복잡해져 단일 제공사만 쓴다.</summary>
    public sealed class CloudSaveModule : ICategoryModule
    {
        public string CategoryId => CloudSaveCategory.Id;

        public Type ServiceType => typeof(ICloudSaveService);

        public CompositionMode Mode => CompositionMode.Single;

        public InitPhase Phase => InitPhase.Services;

        public IPlatformService CreateService(IReadOnlyList<IProvider> providers)
        {
            if (!(providers[0] is CloudSaveProviderBase provider))
            {
                throw new InvalidOperationException($"Provider '{providers[0].ProviderId}' is not a {nameof(CloudSaveProviderBase)}.");
            }

            return new CloudSaveService(provider);
        }

        public IPlatformService CreateUnsupported() => new UnsupportedCloudSaveService();

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => CategoryRegistry.Register(new CloudSaveModule());
    }

    /// <summary>저장 단축 진입점과 게임 데이터 형식 연결.</summary>
    public static class PlatformCloudSave
    {
        public static ICloudSaveService Service => PlatformServices.Get<ICloudSaveService>();

        /// <summary>게임 데이터 형식 버전과 이전 형식 변환. Configure 전이면 1버전, 변환 없음.</summary>
        public static SaveFormat Format { get; private set; }

        /// <summary>기기 안 사본 저장소. 비우면 persistentDataPath의 파일.</summary>
        public static ISlotStore Store { get; private set; }

        /// <summary>서비스 초기화 전에 부른다.</summary>
        public static void Configure(SaveFormat format, ISlotStore store = null)
        {
            Format = format;
            Store = store;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Format = null;
            Store = null;
        }
    }

    /// <summary>저장에 적는 기기 ID. 처음 한 번 만들어 PlayerPrefs에 둔다(기기 고유 ID를 쓰지 않는다).</summary>
    public static class CloudSaveDevice
    {
        private const string Key = "frenil.platform-services.cloudsave.device";

        public static string GetOrCreate()
        {
            var id = PlayerPrefs.GetString(Key, string.Empty);
            if (!string.IsNullOrEmpty(id)) return id;
            id = SystemInfo.deviceType.ToString().ToLowerInvariant() + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            PlayerPrefs.SetString(Key, id);
            PlayerPrefs.Save();
            return id;
        }
    }
}
