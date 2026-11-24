using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 빌드 대상별 프로필을 묶는다. Resources 폴더에 "PlatformServicesConfig" 이름으로 둔다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Config", fileName = "PlatformServicesConfig")]
    public sealed class PlatformServicesConfig : ScriptableObject
    {
        public static readonly string ResourcePath = "PlatformServicesConfig";

        [Tooltip("에디터 플레이 모드에서 빌드 대상과 상관없이 쓸 프로필. 비우면 현재 빌드 대상의 프로필을 쓴다.")]
        [SerializeField] private PlatformServicesProfile editorOverride;

        [SerializeField] private PlatformServicesProfile android;
        [SerializeField] private PlatformServicesProfile windows;
        [SerializeField] private PlatformServicesProfile webGL;

        public PlatformServicesProfile EditorOverride => editorOverride;

        public PlatformServicesProfile Android => android;

        public PlatformServicesProfile Windows => windows;

        public PlatformServicesProfile WebGL => webGL;

        public PlatformServicesProfile GetActiveProfile()
        {
#if UNITY_EDITOR
            if (editorOverride != null) return editorOverride;
#endif
#if UNITY_ANDROID
            return android;
#elif UNITY_WEBGL
            return webGL;
#elif UNITY_STANDALONE_WIN
            return windows;
#else
            return null;
#endif
        }

        /// <summary>
        /// 설정 에셋이 없거나 현재 빌드 대상 칸이 비었을 때 쓸 프로필. 테스트 씬처럼 스스로 프로필을 들고 다니는 곳이 넣는다.
        /// 설정 에셋에 프로필이 있으면 그것이 먼저다.
        /// </summary>
        public static PlatformServicesProfile FallbackProfile { get; set; }

        /// <summary>도메인 리로드를 끈 에디터에서 지난 Play의 값이 남지 않게 한다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => FallbackProfile = null;

        public static PlatformServicesProfile LoadActiveProfile()
        {
            var config = Resources.Load<PlatformServicesConfig>(ResourcePath);
            var profile = config == null ? null : config.GetActiveProfile();
            return profile != null ? profile : FallbackProfile;
        }
    }
}
