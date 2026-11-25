using System.Collections.Generic;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>
    /// 공통 패키지가 알고 있는 카테고리. 설치하지 않은 카테고리도 설정 창 첫 화면에 보여야 하므로
    /// 카테고리 패키지가 아니라 여기에 둔다.
    /// </summary>
    public sealed class CategoryInfo
    {
        private CategoryInfo(string id, string displayName, CompositionMode mode, string assemblyStem)
        {
            Id = id;
            DisplayName = displayName;
            Mode = mode;
            AssemblyStem = assemblyStem;
        }

        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>여러 제공사를 함께 쓰는 방식. 런타임 카테고리 모듈의 Mode와 같아야 한다.</summary>
        public CompositionMode Mode { get; }

        public string PackageName => PackagePrefix + Id;

        /// <summary>어셈블리 이름의 카테고리 부분. 예: CloudSave → Frenil.PlatformServices.CloudSave(.Core).</summary>
        public string AssemblyStem { get; }

        /// <summary>게임 코드가 참조하는 어셈블리: 카테고리 순수 로직(Core)과 서비스.</summary>
        public IReadOnlyList<string> GameAssemblies => new[] { $"Frenil.PlatformServices.{AssemblyStem}.Core", $"Frenil.PlatformServices.{AssemblyStem}" };

        public static readonly string PackagePrefix = "com.frenil.platform-services.";

        /// <summary>설정 창에 보이는 순서.</summary>
        public static readonly IReadOnlyList<CategoryInfo> All = new[]
        {
            new CategoryInfo("ads", "광고", CompositionMode.Priority, "Ads"),
            new CategoryInfo("purchase", "결제", CompositionMode.Single, "Purchase"),
            new CategoryInfo("auth", "계정", CompositionMode.Single, "Auth"),
            new CategoryInfo("analytics", "분석", CompositionMode.Broadcast, "Analytics"),
            new CategoryInfo("cloudsave", "저장", CompositionMode.Single, "CloudSave"),
            new CategoryInfo("achievements", "업적", CompositionMode.Single, "Achievements"),
            new CategoryInfo("content", "리소스", CompositionMode.Single, "Content"),
        };

        public static CategoryInfo Find(string id)
        {
            foreach (var info in All)
            {
                if (info.Id == id) return info;
            }

            return null;
        }

        public static string ModeLabel(CompositionMode mode)
        {
            switch (mode)
            {
                case CompositionMode.Priority: return "우선순위 대체 (여러 개, 순서대로)";
                case CompositionMode.Broadcast: return "동시 전송 (여러 개, 모두에게)";
                default: return "단일 (하나만)";
            }
        }
    }
}
