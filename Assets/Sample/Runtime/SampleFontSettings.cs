using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>
    /// 테스트 화면의 한글 글꼴. WebGL에는 OS 글꼴 대체가 없어, Unity 기본 글꼴인 Text가 한글을 그리지 못한다.
    /// Resources/SampleFontSettings 에 두고 <see cref="WebGLKoreanFont"/>가 읽는다.
    /// </summary>
    public sealed class SampleFontSettings : ScriptableObject
    {
        public const string ResourcePath = "SampleFontSettings";

        [SerializeField] private Font _korean;

        public Font Korean => _korean;
    }
}
