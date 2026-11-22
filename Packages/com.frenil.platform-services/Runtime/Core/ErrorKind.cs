namespace Frenil.PlatformServices
{
    /// <summary>게임 UI가 안내를 고를 수 있는 오류 범주.</summary>
    public enum ErrorKind
    {
        None = 0,

        /// <summary>사용자가 결제나 로그인 창을 닫음. 안내 없음.</summary>
        Cancelled,

        /// <summary>플랫폼 미지원 또는 제공사 미설치. 기능을 숨긴다.</summary>
        NotSupported,

        /// <summary>광고 미준비, 초기화 전. 잠시 후 다시.</summary>
        NotReady,

        /// <summary>타임아웃, 오프라인. 재시도.</summary>
        Network,

        /// <summary>SDK가 돌려준 오류. 원문 코드를 함께 남긴다.</summary>
        Sdk,

        /// <summary>서버 검증 실패, 한도 초과.</summary>
        Backend,

        /// <summary>결제는 됐을 수 있으나 지급 확인 전.</summary>
        Pending,
    }
}
