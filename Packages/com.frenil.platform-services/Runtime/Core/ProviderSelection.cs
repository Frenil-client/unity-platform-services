using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices
{
    /// <summary>프로필에 적힌 제공사 목록에서 실제로 쓸 제공사를 고른 결과.</summary>
    public sealed class ProviderSelectionResult
    {
        internal ProviderSelectionResult(IReadOnlyList<string> selected, IReadOnlyList<string> warnings)
        {
            Selected = selected;
            Warnings = warnings;
        }

        /// <summary>쓸 제공사 ID. 순서가 우선순위다.</summary>
        public IReadOnlyList<string> Selected { get; }

        /// <summary>건너뛴 제공사와 그 이유. 개발 빌드에서 경고로 남긴다.</summary>
        public IReadOnlyList<string> Warnings { get; }
    }

    /// <summary>제공사 선택 규칙 (5.3). 엔진 참조 없이 테스트한다.</summary>
    public static class ProviderSelection
    {
        public static ProviderSelectionResult Resolve(
            string categoryId,
            IReadOnlyList<string> requested,
            Func<string, bool> isAvailable,
            CompositionMode mode)
        {
            if (isAvailable == null) throw new ArgumentNullException(nameof(isAvailable));

            var selected = new List<string>();
            var warnings = new List<string>();
            if (requested == null) return new ProviderSelectionResult(selected, warnings);

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in requested)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    warnings.Add($"[{categoryId}] Empty provider id in profile was skipped.");
                    continue;
                }

                if (!seen.Add(id))
                {
                    warnings.Add($"[{categoryId}] Provider '{id}' is listed more than once. Only the first entry is used.");
                    continue;
                }

                if (!isAvailable(id))
                {
                    warnings.Add($"[{categoryId}] Provider '{id}' is not compiled (SDK missing or symbol not set) and was skipped.");
                    continue;
                }

                selected.Add(id);
            }

            if (mode == CompositionMode.Single && selected.Count > 1)
            {
                for (var i = 1; i < selected.Count; i++)
                {
                    warnings.Add($"[{categoryId}] Category allows a single provider. '{selected[i]}' was ignored, '{selected[0]}' is used.");
                }

                selected.RemoveRange(1, selected.Count - 1);
            }

            return new ProviderSelectionResult(selected, warnings);
        }
    }
}
