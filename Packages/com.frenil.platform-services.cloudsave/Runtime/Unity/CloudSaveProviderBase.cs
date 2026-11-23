using UnityEngine;

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>
    /// 저장 제공사 어댑터의 기반. 제공사는 저장 글자(봉투)를 슬롯 이름으로 읽고 쓰기만 한다.
    /// 로컬 사본, 백업, 충돌 규칙, 형식 변환, 업로드 대기는 서비스가 맡는다.
    /// </summary>
    public abstract class CloudSaveProviderBase : IProvider
    {
        protected CloudSaveProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        /// <summary>
        /// 기기 밖 저장소인지. false(local-file)면 서비스는 로컬 사본만 쓰고 Read/Write를 부르지 않는다.
        /// </summary>
        public abstract bool IsRemote { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>슬롯의 저장 글자. 없으면 성공에 null.</summary>
        public virtual Awaitable<Result<string>> ReadAsync(string playerKey, string slot) =>
            AwaitableUtil.Completed(Result<string>.Fail(ErrorKind.NotSupported, "Local provider has no remote storage.", ProviderId));

        public virtual Awaitable<Result> WriteAsync(string playerKey, string slot, string text) =>
            AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported, "Local provider has no remote storage.", ProviderId));

        public virtual Awaitable<Result> DeleteAsync(string playerKey, string slot) =>
            AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported, "Local provider has no remote storage.", ProviderId));
    }
}
