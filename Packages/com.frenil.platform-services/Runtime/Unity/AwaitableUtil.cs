using System;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// Awaitable 도우미. 기다리는 시간은 "지연 함수"로 주입할 수 있어, 테스트는 즉시 끝나는 지연으로 시간 초과를 재현한다.
    /// WebGL에서도 쓸 수 있게 스레드 없이 프레임 단위로 기다린다.
    /// </summary>
    public static class AwaitableUtil
    {
        /// <summary>실제 시간(Time.timeScale과 무관)으로 기다리는 기본 지연. 앱이 멈춰 있던 시간은 세지 않는다(AppLifecycle).</summary>
        public static readonly Func<float, Awaitable> RealtimeDelay = DelayRealtimeAsync;

        /// <summary>바로 끝나는 지연. 테스트용.</summary>
        public static readonly Func<float, Awaitable> ImmediateDelay = _ => CompletedVoid();

        public static Awaitable<T> Completed<T>(T value)
        {
            var source = new AwaitableCompletionSource<T>();
            source.SetResult(value);
            return source.Awaitable;
        }

        public static Awaitable CompletedVoid()
        {
            var source = new AwaitableCompletionSource();
            source.SetResult();
            return source.Awaitable;
        }

        /// <summary>끝나지 않는 Awaitable. 응답 유실, 콜백 누락을 흉내 낼 때 쓴다.</summary>
        public static Awaitable<T> Never<T>() => new AwaitableCompletionSource<T>().Awaitable;

        public static async Awaitable DelayRealtimeAsync(float seconds)
        {
            if (seconds <= 0f) return;
            // 광고, 결제 창, 로그인 창으로 앱이 백그라운드에 간 동안은 흐르지 않는 시계로 잰다.
            // 복귀 직후 OnApplicationPause(false)보다 먼저 이어져도 멈춘 시점에 고정돼 있어 시간 초과로 보지 않는다.
            var end = AppLifecycle.ActiveSeconds + seconds;
            while (AppLifecycle.ActiveSeconds < end)
            {
                await Awaitable.NextFrameAsync();
            }
        }

        /// <summary>
        /// task가 seconds 안에 끝나지 않으면 onTimeout의 값을 돌려준다. task가 이미 끝났으면 바로 그 결과를 돌려준다.
        /// 시간이 지난 뒤 늦게 끝난 task의 결과는 버린다.
        /// </summary>
        public static async Awaitable<T> WithTimeout<T>(Awaitable<T> task, float seconds, Func<T> onTimeout,
            Func<float, Awaitable> delay = null)
        {
            if (task == null) throw new ArgumentNullException(nameof(task));
            if (onTimeout == null) throw new ArgumentNullException(nameof(onTimeout));

            var awaiter = task.GetAwaiter();
            if (awaiter.IsCompleted) return awaiter.GetResult();

            var source = new AwaitableCompletionSource<T>();
            Forward(task, source);
            Expire(seconds, delay ?? RealtimeDelay, source, onTimeout);
            return await source.Awaitable;
        }

        private static async void Forward<T>(Awaitable<T> task, AwaitableCompletionSource<T> source)
        {
            try
            {
                source.TrySetResult(await task);
            }
            catch (Exception e)
            {
                source.TrySetException(e);
            }
        }

        private static async void Expire<T>(float seconds, Func<float, Awaitable> delay, AwaitableCompletionSource<T> source,
            Func<T> onTimeout)
        {
            try
            {
                await delay(seconds);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            source.TrySetResult(onTimeout());
        }
    }
}
