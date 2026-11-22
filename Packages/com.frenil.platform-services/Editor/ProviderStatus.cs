using System.Collections.Generic;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>설정 창의 제공사 상태 (SPEC 5.4).</summary>
    public enum ProviderState
    {
        /// <summary>SDK가 감지되지 않아 제공사 어셈블리가 컴파일되지 않았다.</summary>
        SdkMissing = 0,

        /// <summary>SDK가 Assets/에 있지만 심볼이 없어 컴파일되지 않았다.</summary>
        SymbolMissing,

        /// <summary>컴파일됐지만 현재 빌드 대상 프로필에 등록되지 않았다.</summary>
        Installed,

        /// <summary>프로필에 등록돼 실행 때 쓰인다.</summary>
        Applied,

        /// <summary>적용됐지만 설정이 비었거나 프로젝트 설정 검사가 실패했다.</summary>
        NeedsSetup,
    }

    internal static class ProviderStatus
    {
        public static bool IsCompiled(ProviderDescriptor descriptor, HashSet<string> loadedAssemblies)
        {
            if (descriptor.InstallKind == SdkInstallKind.None) return true;
            return !string.IsNullOrEmpty(descriptor.AssemblyName) && loadedAssemblies.Contains(descriptor.AssemblyName);
        }

        public static ProviderState Evaluate(
            ProviderDescriptor descriptor,
            HashSet<string> loadedAssemblies,
            IReadOnlyList<ProviderEntry> profileEntries,
            List<string> issues)
        {
            issues?.Clear();

            if (!IsCompiled(descriptor, loadedAssemblies))
            {
                return descriptor.InstallKind == SdkInstallKind.PackageOrAssets && descriptor.IsSdkTypePresent()
                    ? ProviderState.SymbolMissing
                    : ProviderState.SdkMissing;
            }

            ProviderEntry entry = null;
            if (profileEntries != null)
            {
                foreach (var candidate in profileEntries)
                {
                    if (candidate != null && candidate.ProviderId == descriptor.ProviderId)
                    {
                        entry = candidate;
                        break;
                    }
                }
            }

            if (entry == null) return ProviderState.Installed;

            var found = new List<string>();
            if (descriptor.ResolveSettingsType() != null && entry.Settings == null)
            {
                found.Add("프로필에 설정 에셋이 연결되지 않았습니다. 제공사 화면에서 설정 에셋을 만들거나 연결하세요.");
            }

            var extension = ProviderCatalog.FindExtension(descriptor.CategoryId, descriptor.ProviderId);
            if (extension != null)
            {
                foreach (var issue in extension.Validate(entry.Settings))
                {
                    if (!string.IsNullOrEmpty(issue)) found.Add(issue);
                }
            }

            issues?.AddRange(found);
            return found.Count == 0 ? ProviderState.Applied : ProviderState.NeedsSetup;
        }

        public static string Label(ProviderState state)
        {
            switch (state)
            {
                case ProviderState.SdkMissing: return "SDK 없음";
                case ProviderState.SymbolMissing: return "심볼 필요";
                case ProviderState.Installed: return "설치됨";
                case ProviderState.Applied: return "적용됨";
                default: return "설정 필요";
            }
        }

        public static bool CanApply(ProviderState state)
        {
            return state != ProviderState.SdkMissing && state != ProviderState.SymbolMissing;
        }

        public static bool IsApplied(ProviderState state)
        {
            return state == ProviderState.Applied || state == ProviderState.NeedsSetup;
        }
    }
}
