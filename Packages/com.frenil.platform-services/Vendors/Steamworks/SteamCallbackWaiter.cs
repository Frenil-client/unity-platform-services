using System;
using Steamworks;
using UnityEngine;

namespace Frenil.PlatformServices.Vendors.Steamworks
{
    /// <summary>
    /// Steam 콜백 하나를 조건이 맞을 때까지 기다린다. 시간이 지나면 onTimeout의 값을 돌려주고 구독을 푼다.
    /// 콜백은 SteamAPI.RunCallbacks(메인 스레드)에서 오므로 결과도 메인 스레드에서 이어진다.
    /// </summary>
    public static class SteamCallbackWaiter
    {
        /// <summary>구독을 먼저 걸고 start를 부른다(start 안에서 바로 콜백이 와도 놓치지 않는다).</summary>
        public static async Awaitable<TResult> WaitAsync<TCallback, TResult>(
            Action start, Func<TCallback, bool> match, Func<TCallback, TResult> map, float timeoutSeconds, Func<TResult> onTimeout)
            where TCallback : struct
        {
            var source = new AwaitableCompletionSource<TResult>();
            var callback = Callback<TCallback>.Create(data =>
            {
                if (match(data)) source.TrySetResult(map(data));
            });

            try
            {
                start();
                return await AwaitableUtil.WithTimeout(source.Awaitable, timeoutSeconds, onTimeout);
            }
            finally
            {
                callback.Dispose();
            }
        }
    }
}
