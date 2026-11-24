using System.Text;
using Frenil.PlatformServices.Vendors.Steamworks;
using Steamworks;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.CloudSave.SteamCloud
{
    /// <summary>
    /// Steam Cloud 저장 제공사 (SPEC 6.5). ISteamRemoteStorage의 파일 API로 저장 글자(봉투)를 슬롯마다 파일 하나에 쓴다.
    /// - 파일 이름: <c>ps_&lt;사용자&gt;_&lt;슬롯&gt;.sav</c>. Steam Cloud는 Steam 계정마다 따로지만, 같은 계정에서 게임 사용자가 바뀌어도 섞이지 않게 사용자를 넣는다.
    /// - FileWrite는 Steam의 로컬 캐시에 바로 쓰고, 업로드는 Steam이 게임 종료 때 한다. 다른 기기 저장은 다음 실행에서 받는다.
    /// - 계정이나 앱의 Steam Cloud가 꺼져 있어도 쓰기는 로컬 캐시에 성공한다. 상태는 <see cref="IsCloudEnabled"/>로 본다.
    /// - 용량 초과 등으로 FileWrite가 false면 Sdk(STEAM_WRITE). 서비스는 기기 사본을 남기고 업로드 대기로 둔다.
    /// </summary>
    public sealed class SteamCloudSaveProvider : CloudSaveProviderBase
    {
        public const string Id = "steam-cloud";

        [Preserve]
        public SteamCloudSaveProvider(ProviderContext context)
            : base(context)
        {
        }

        public override bool IsRemote => true;

        /// <summary>계정과 앱 모두 Steam Cloud를 켰는지. 끄면 기기 안 Steam 캐시에만 남는다.</summary>
        public static bool IsCloudEnabled =>
            SteamworksVendor.IsInitialized && SteamRemoteStorage.IsCloudEnabledForAccount() && SteamRemoteStorage.IsCloudEnabledForApp();

        public override Awaitable<Result> InitializeAsync()
        {
            var result = SteamworksVendor.Initialize(SteamworksSettings.AppIdOf(Context.Settings), ProviderId);
            if (result.IsSuccess && SteamRemoteStorage.GetQuota(out var total, out var available))
            {
                Debug.Log($"[PlatformServices] Steam Cloud quota {available}/{total} bytes, enabled {IsCloudEnabled}.");
            }

            return AwaitableUtil.Completed(result);
        }

        public override Awaitable<Result<string>> ReadAsync(string playerKey, string slot)
        {
            if (!SteamworksVendor.IsInitialized) return AwaitableUtil.Completed(NotReady<string>());

            var file = FileName(playerKey, slot);
            if (!SteamRemoteStorage.FileExists(file)) return AwaitableUtil.Completed(Result<string>.Ok(null));

            var size = SteamRemoteStorage.GetFileSize(file);
            var buffer = new byte[size];
            var read = size > 0 ? SteamRemoteStorage.FileRead(file, buffer, size) : 0;
            if (read != size)
            {
                return AwaitableUtil.Completed(Result<string>.Fail(ErrorKind.Sdk, $"FileRead '{file}' read {read}/{size} bytes.", ProviderId, "STEAM_READ"));
            }

            return AwaitableUtil.Completed(Result<string>.Ok(Encoding.UTF8.GetString(buffer)));
        }

        public override Awaitable<Result> WriteAsync(string playerKey, string slot, string text)
        {
            if (!SteamworksVendor.IsInitialized) return AwaitableUtil.Completed(NotReady());

            var file = FileName(playerKey, slot);
            var bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            if (!SteamRemoteStorage.FileWrite(file, bytes, bytes.Length))
            {
                SteamRemoteStorage.GetQuota(out _, out var available);
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk,
                    $"FileWrite '{file}' ({bytes.Length} bytes) failed. Available quota {available} bytes.", ProviderId, "STEAM_WRITE"));
            }

            return AwaitableUtil.Completed(Result.Success);
        }

        public override Awaitable<Result> DeleteAsync(string playerKey, string slot)
        {
            if (!SteamworksVendor.IsInitialized) return AwaitableUtil.Completed(NotReady());

            var file = FileName(playerKey, slot);
            if (SteamRemoteStorage.FileExists(file) && !SteamRemoteStorage.FileDelete(file))
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, $"FileDelete '{file}' failed.", ProviderId, "STEAM_DELETE"));
            }

            return AwaitableUtil.Completed(Result.Success);
        }

        /// <summary>Steam Cloud 파일 이름. 영문자, 숫자, -, _ 만 남긴다.</summary>
        public static string FileName(string playerKey, string slot) => $"ps_{Safe(playerKey)}_{Safe(slot)}.sav";

        private static string Safe(string value)
        {
            var text = new StringBuilder();
            foreach (var c in value ?? "_") text.Append(c < 128 && (char.IsLetterOrDigit(c) || c == '-' || c == '_') ? c : '_');
            return text.Length == 0 ? "_" : text.ToString();
        }

        private Result NotReady() => Result.Fail(ErrorKind.NotReady, "Steamworks is not initialized.", ProviderId, "STEAM_NOT_INITIALIZED");

        private Result<T> NotReady<T>() => Result<T>.Fail(ErrorKind.NotReady, "Steamworks is not initialized.", ProviderId, "STEAM_NOT_INITIALIZED");

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(CloudSaveCategory.Id, Id, context => new SteamCloudSaveProvider(context));
        }
    }
}
