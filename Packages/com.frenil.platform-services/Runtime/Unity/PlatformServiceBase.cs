using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 카테고리 서비스 구현의 기반. 초기화를 한 번만 실행하는 규칙을 맡는다.
    /// </summary>
    public abstract class PlatformServiceBase : IPlatformService
    {
        private Result _lastInitResult;

        protected PlatformServiceBase(IReadOnlyList<string> activeProviders)
        {
            ActiveProviders = activeProviders ?? new List<string>();
        }

        public virtual bool IsSupported => true;

        public ServiceState State { get; private set; }

        /// <summary>기본은 생성 때 받은 목록. 초기화 뒤 일부 제공사만 남는 카테고리는 재정의한다.</summary>
        public virtual IReadOnlyList<string> ActiveProviders { get; }

        public async Awaitable<Result> InitializeAsync()
        {
            if (State == ServiceState.Ready) return Result.Success;

            if (State == ServiceState.Initializing)
            {
                // 먼저 시작한 초기화가 끝날 때까지 기다린다. WebGL에서도 쓸 수 있게 프레임 단위로 기다린다.
                while (State == ServiceState.Initializing)
                {
                    await Awaitable.NextFrameAsync();
                }

                return _lastInitResult;
            }

            State = ServiceState.Initializing;
            _lastInitResult = await OnInitializeAsync();
            State = _lastInitResult.IsSuccess ? ServiceState.Ready : ServiceState.Failed;
            return _lastInitResult;
        }

        protected abstract Awaitable<Result> OnInitializeAsync();
    }

    /// <summary>쓸 제공사가 없는 카테고리 서비스의 기반. 모든 호출이 NotSupported다.</summary>
    public abstract class UnsupportedServiceBase : IPlatformService
    {
        private static readonly IReadOnlyList<string> s_empty = new List<string>();

        protected UnsupportedServiceBase(string categoryId)
        {
            CategoryId = categoryId;
        }

        protected string CategoryId { get; }

        public bool IsSupported => false;

        public ServiceState State => ServiceState.NotInitialized;

        public IReadOnlyList<string> ActiveProviders => s_empty;

        public Awaitable<Result> InitializeAsync() => Completed(NotSupportedResult());

        protected Result NotSupportedResult()
        {
            return Result.Fail(ErrorKind.NotSupported, $"No provider is available for '{CategoryId}' on this platform.");
        }

        protected static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }
    }
}
