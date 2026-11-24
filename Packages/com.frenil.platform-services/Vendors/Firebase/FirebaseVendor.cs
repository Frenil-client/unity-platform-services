using System;
using Firebase;
using UnityEngine;

namespace Frenil.PlatformServices.Vendors.Firebase
{
    /// <summary>
    /// 여러 카테고리(계정, 분석)가 함께 쓰는 Firebase 초기화 (SPEC 4.5 Vendors).
    /// CheckAndFixDependenciesAsync를 한 번만 부르고, 처음 부른 제공사의 결과를 나머지가 같이 쓴다. 실패했으면 다음 호출이 다시 시도한다.
    /// 설정은 google-services.json(Assets/ 아래)에서 Firebase 에디터 도구가 만든 값을 쓴다.
    /// </summary>
    public static class FirebaseVendor
    {
        private static Awaitable<Result> s_running;

        public static bool IsInitialized { get; private set; }

        public static FirebaseApp App => IsInitialized ? FirebaseApp.DefaultInstance : null;

        public static Awaitable<Result> InitializeAsync(string providerId = null)
        {
            if (IsInitialized) return AwaitableUtil.Completed(Result.Success);
            return s_running ??= RunAsync(providerId);
        }

        private static async Awaitable<Result> RunAsync(string providerId)
        {
            try
            {
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status != DependencyStatus.Available)
                {
                    // Google Play 서비스가 없거나 오래된 기기. 고칠 수 없으면 Firebase 제공사는 쓰지 못한다.
                    return Result.Fail(ErrorKind.Sdk, $"Firebase dependencies are not available: {status}.", providerId, status.ToString());
                }

                var app = FirebaseApp.DefaultInstance;
                IsInitialized = true;
                Debug.Log($"[PlatformServices] Firebase initialized (project {app.Options.ProjectId}).");
                return Result.Success;
            }
            catch (Exception e)
            {
                // google-services.json이 없으면 DefaultInstance가 예외를 던진다.
                return Result.Fail(ErrorKind.Sdk, $"Firebase initialization failed: {e.Message}", providerId, "FIREBASE_INIT");
            }
            finally
            {
                s_running = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            // FirebaseApp은 프로세스에 하나 남는다. 다시 확인만 하도록 표시만 지운다.
            IsInitialized = false;
            s_running = null;
        }
    }
}
