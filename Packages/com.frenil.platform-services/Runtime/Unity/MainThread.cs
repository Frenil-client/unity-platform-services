using System;
using System.Threading;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// SDK 콜백을 메인 스레드로 넘긴다 (SPEC 5.5). 어댑터는 SDK 콜백을 받으면 Post로 넘긴 뒤 상태를 바꾼다.
    /// 메인 스레드에서 부르면 바로 실행한다.
    /// </summary>
    public static class MainThread
    {
        private static SynchronizationContext s_context;
        private static int s_threadId = -1;

        public static bool IsMainThread => s_threadId < 0 || Thread.CurrentThread.ManagedThreadId == s_threadId;

        public static void Post(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));

            if (s_context == null || IsMainThread)
            {
                action();
                return;
            }

            s_context.Post(_ => action(), null);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void CaptureOnPlay() => Capture();

#if UNITY_EDITOR
        // 에디터 테스트(플레이 전)에서도 메인 스레드를 안다.
        [UnityEditor.InitializeOnLoadMethod]
        private static void CaptureInEditor() => Capture();
#endif

        private static void Capture()
        {
            s_context = SynchronizationContext.Current;
            s_threadId = Thread.CurrentThread.ManagedThreadId;
        }
    }
}
