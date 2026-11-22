namespace Frenil.PlatformServices
{
    /// <summary>한 카테고리에서 여러 제공사를 함께 쓰는 방식. 카테고리 패키지가 정한다.</summary>
    public enum CompositionMode
    {
        /// <summary>제공사 하나만. 둘 이상 등록하면 첫 번째만 쓴다.</summary>
        Single = 0,

        /// <summary>모든 제공사로 동시에 보낸다. 하나가 실패해도 나머지는 계속.</summary>
        Broadcast,

        /// <summary>목록 순서대로 준비된 첫 제공사를 쓰고, 실패하면 다음 제공사로 넘긴다.</summary>
        Priority,
    }
}
