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

        public static PlatformServicesProfile LoadActiveProfile()
        {
            var config = Resources.Load<PlatformServicesConfig>(ResourcePath);
            return config == null ? null : config.GetActiveProfile();
        }
    }
}
