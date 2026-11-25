using System.Collections.Generic;
using System.Text;
using Frenil.PlatformServices;

namespace PlatformServicesSample
{
    /// <summary>테스트 화면에 보여 줄 카테고리. 카테고리 타입을 직접 참조하지 않고 ID로 조회한다.</summary>
    public static class SampleCategories
    {
        public static readonly IReadOnlyList<(string id, string name)> All = new[]
        {
            ("ads", "광고"),
            ("purchase", "결제"),
            ("auth", "계정"),
            ("analytics", "분석"),
            ("cloudsave", "저장"),
            ("achievements", "업적"),
            ("content", "리소스"),
        };

        /// <summary>
        /// 카테고리 패키지가 설치돼 이 샘플의 그 카테고리 코드(창, 시나리오)가 컴파일됐는지.
        /// 패키지를 설치하면 다시 컴파일되며 true가 된다(asmdef versionDefines).
        /// </summary>
        public static bool IsInstalled(string id)
        {
            switch (id)
            {
#if PS_SAMPLE_HAS_ADS
                case "ads": return true;
#endif
#if PS_SAMPLE_HAS_PURCHASE
                case "purchase": return true;
#endif
#if PS_SAMPLE_HAS_AUTH
                case "auth": return true;
#endif
#if PS_SAMPLE_HAS_ANALYTICS
                case "analytics": return true;
#endif
#if PS_SAMPLE_HAS_CLOUDSAVE
                case "cloudsave": return true;
#endif
#if PS_SAMPLE_HAS_ACHIEVEMENTS
                case "achievements": return true;
#endif
#if PS_SAMPLE_HAS_CONTENT
                case "content": return true;
#endif
                default: return false;
            }
        }

        public static string PackageOf(string id) => "com.frenil.platform-services." + id;

        public static string NameOf(string id)
        {
            foreach (var (categoryId, name) in All)
            {
                if (categoryId == id) return name;
            }

            return id;
        }

        /// <summary>카테고리 상태 한 줄. 예: "지원 · Ready · fake-a, fake".</summary>
        public static string Describe(string categoryId)
        {
            if (!IsInstalled(categoryId))
            {
                return "<color=#9e9e9e>미설치 · 카테고리 적용 필요 (Window ▸ Frenil ▸ Platform Services)</color>";
            }

            if (!CategoryRegistry.TryGet(categoryId, out var module))
            {
                return "<color=#9e9e9e>카테고리 모듈 없음 (뼈대 단계)</color>";
            }

            if (!PlatformServices.TryGet(module.ServiceType, out var service))
            {
                return "<color=#9e9e9e>서비스 없음</color>";
            }

            if (!service.IsSupported)
            {
                return "<color=#ffb74d>미지원 · 프로필에 쓸 제공사 없음</color>";
            }

            var builder = new StringBuilder();
            builder.Append("<color=#81c784>지원</color> · ").Append(service.State);
            if (service.ActiveProviders.Count > 0)
            {
                builder.Append(" · ").Append(string.Join(" > ", service.ActiveProviders));
            }

            return builder.ToString();
        }
    }
}
