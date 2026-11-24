using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;
using UnityEngine.Networking;

namespace Frenil.PlatformServices.Vendors.FirebaseWeb
{
    /// <summary>JS 브리지의 결과. ok가 false면 code와 message가 있다.</summary>
    [Serializable]
    public sealed class FirebaseWebReply
    {
        public bool ok;
        public string code;
        public string message;
        public string projectId;
        public bool analytics;
        public string uid;
        public string token;
        public bool anonymous;
        public string name;
    }

    /// <summary>
    /// WebGL에서 Firebase JS SDK(compat)를 쓰는 공통 통로 (계정 `firebase-web`, 분석 `firebase-web`).
    /// - 설정은 StreamingAssets/firebase-web-config.json(웹 앱 등록 때 받는 firebaseConfig 객체)을 실행 중에 읽는다. 저장소에는 넣지 않는다.
    /// - SDK는 처음 초기화 때 gstatic CDN에서 받는다. 버전은 <see cref="SdkVersion"/>.
    /// - 에디터와 다른 플랫폼에서는 NotSupported다(JS가 없다).
    /// </summary>
    public static class FirebaseWebBridge
    {
        /// <summary>불러올 Firebase JS SDK 버전(compat 빌드가 있는 버전).</summary>
        public static readonly string SdkVersion = "10.14.1";

        public static readonly string ConfigFileName = "firebase-web-config.json";

        private static readonly Dictionary<int, AwaitableCompletionSource<FirebaseWebReply>> s_pending =
            new Dictionary<int, AwaitableCompletionSource<FirebaseWebReply>>();

        private static int s_nextId;
        private static Awaitable<Result> s_initializing;

        public static bool IsInitialized { get; private set; }

        public static bool HasAnalytics { get; private set; }

        public static bool IsAvailable =>
#if UNITY_WEBGL && !UNITY_EDITOR
            true;
#else
            false;
#endif

        public static Awaitable<Result> InitializeAsync(string providerId)
        {
            if (!IsAvailable)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.NotSupported, "Firebase JS runs only in WebGL builds.", providerId, "FIREBASE_WEB_PLATFORM"));
            }

            if (IsInitialized) return AwaitableUtil.Completed(Result.Success);
            return s_initializing ??= RunInitializeAsync(providerId);
        }

        private static async Awaitable<Result> RunInitializeAsync(string providerId)
        {
            try
            {
                var config = await LoadConfigAsync();
                if (config == null)
                {
                    return Result.Fail(ErrorKind.Sdk, $"StreamingAssets/{ConfigFileName} is missing.", providerId, "FIREBASE_WEB_CONFIG");
                }

                var reply = await CallAsync(id => Init(SdkVersion, config, id));
                if (!reply.ok) return Result.Fail(ErrorKind.Sdk, reply.message, providerId, reply.code);

                IsInitialized = true;
                HasAnalytics = reply.analytics;
                Debug.Log($"[PlatformServices] Firebase JS {SdkVersion} initialized (project {reply.projectId}, analytics {reply.analytics}).");
                return Result.Success;
            }
            finally
            {
                s_initializing = null;
            }
        }

        private static async Awaitable<string> LoadConfigAsync()
        {
            var url = Application.streamingAssetsPath + "/" + ConfigFileName;
            using (var request = UnityWebRequest.Get(url))
            {
                await request.SendWebRequest();
                return request.result == UnityWebRequest.Result.Success ? request.downloadHandler.text : null;
            }
        }

        public static Awaitable<FirebaseWebReply> SignInAsync() => CallAsync(SignIn);

        public static Awaitable<FirebaseWebReply> GetTokenAsync(bool force) => CallAsync(id => GetToken(force ? 1 : 0, id));

        public static Awaitable<FirebaseWebReply> SignOutAsync() => CallAsync(SignOut);

        /// <summary>분석이 없으면(measurementId 없음) false.</summary>
        public static bool LogEvent(string name, string parametersJson) => IsAvailable && IsInitialized && LogEventJs(name, parametersJson ?? "{}") != 0;

        public static void SetUserId(string playerId)
        {
            if (IsAvailable && IsInitialized) SetUserIdJs(playerId);
        }

        public static void SetCollectionEnabled(bool enabled)
        {
            if (IsAvailable) SetCollection(enabled ? 1 : 0);
        }

        private static Awaitable<FirebaseWebReply> CallAsync(Action<int> call)
        {
            if (!IsAvailable)
            {
                return AwaitableUtil.Completed(new FirebaseWebReply { ok = false, code = "FIREBASE_WEB_PLATFORM", message = "Firebase JS runs only in WebGL builds." });
            }

            SetCallback(OnReply);
            var id = ++s_nextId;
            var source = new AwaitableCompletionSource<FirebaseWebReply>();
            s_pending[id] = source;
            call(id);
            return source.Awaitable;
        }

        [MonoPInvokeCallback(typeof(Action<int, string>))]
        private static void OnReply(int id, string json)
        {
            if (!s_pending.TryGetValue(id, out var source)) return;
            s_pending.Remove(id);

            FirebaseWebReply reply;
            try
            {
                reply = JsonUtility.FromJson<FirebaseWebReply>(json) ?? new FirebaseWebReply { ok = false, code = "FIREBASE_WEB_REPLY", message = "Empty reply" };
            }
            catch (Exception e)
            {
                reply = new FirebaseWebReply { ok = false, code = "FIREBASE_WEB_REPLY", message = e.Message };
            }

            source.TrySetResult(reply);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_pending.Clear();
            s_initializing = null;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_SetCallback")]
        private static extern void SetCallback(Action<int, string> callback);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_Init")]
        private static extern void Init(string sdkVersion, string configJson, int id);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_SignIn")]
        private static extern void SignIn(int id);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_GetToken")]
        private static extern void GetToken(int force, int id);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_SignOut")]
        private static extern void SignOut(int id);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_LogEvent")]
        private static extern int LogEventJs(string name, string parametersJson);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_SetUserId")]
        private static extern void SetUserIdJs(string playerId);

        [DllImport("__Internal", EntryPoint = "PSFirebaseWeb_SetCollection")]
        private static extern void SetCollection(int enabled);
#else
        private static void SetCallback(Action<int, string> callback) { }
        private static void Init(string sdkVersion, string configJson, int id) { }
        private static void SignIn(int id) { }
        private static void GetToken(int force, int id) { }
        private static void SignOut(int id) { }
        private static int LogEventJs(string name, string parametersJson) => 0;
        private static void SetUserIdJs(string playerId) { }
        private static void SetCollection(int enabled) { }
#endif
    }
}
