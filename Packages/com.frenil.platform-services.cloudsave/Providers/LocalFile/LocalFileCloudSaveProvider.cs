using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.CloudSave.LocalFile
{
    /// <summary>
    /// 기기 안에만 저장하는 제공사 (SPEC 6.5 Android, WebGL). 클라우드가 없어 서비스는 사본(persistentDataPath)만 쓴다.
    /// 백업, 깨짐 검사, 형식 변환은 서비스가 하므로 이 제공사가 할 일은 없다. 프로필에서 "기기 저장"을 고르는 표시다.
    /// </summary>
    public sealed class LocalFileCloudSaveProvider : CloudSaveProviderBase
    {
        public const string Id = "local-file";

        [Preserve]
        public LocalFileCloudSaveProvider(ProviderContext context)
            : base(context)
        {
        }

        public override bool IsRemote => false;

        public override Awaitable<Result> InitializeAsync() => AwaitableUtil.Completed(Result.Success);

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(CloudSaveCategory.Id, Id, context => new LocalFileCloudSaveProvider(context));
        }
    }
}
