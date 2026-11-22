using System;
using System.Collections.Generic;
using UnityEditor;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>SDK가 프로젝트에 들어오는 방식.</summary>
    public enum SdkInstallKind
    {
        /// <summary>외부 SDK가 없다 (가짜 제공사, 로컬 파일 저장 등). 항상 컴파일된다.</summary>
        None = 0,

        /// <summary>UPM 패키지로만 들어온다. versionDefines가 자동으로 감지한다.</summary>
        Package,

        /// <summary>UPM 패키지 또는 Assets/ 폴더(.unitypackage)로 들어온다. Assets/로 들어오면 심볼을 직접 넣는다.</summary>
        PackageOrAssets,
    }

    /// <summary>
    /// 제공사 카탈로그 항목. SDK가 없어 제공사 어셈블리가 컴파일되지 않아도 설정 창에 보여야 하므로
    /// 카테고리 패키지의 Editor 어셈블리(SDK 참조 없음)에 둔다.
    /// </summary>
    public sealed class ProviderDescriptor
    {
        public string CategoryId { get; set; }

        public string ProviderId { get; set; }

        public string DisplayName { get; set; }

        /// <summary>표시용 플랫폼 이름. 예: "Android".</summary>
        public string Platforms { get; set; }

        /// <summary>제공사 런타임 어셈블리 이름. 로드돼 있으면 컴파일된 것이다.</summary>
        public string AssemblyName { get; set; }

        public SdkInstallKind InstallKind { get; set; }

        /// <summary>제공사 asmdef의 defineConstraints 심볼. 예: "PS_SDK_ADMOB".</summary>
        public string SdkSymbol { get; set; }

        /// <summary>SDK가 UPM 패키지일 때의 패키지 이름. versionDefines의 리소스 이름과 같다.</summary>
        public string SdkPackageName { get; set; }

        /// <summary>설정 창의 "SDK 설치" 버튼이 Client.Add에 넘길 값. null이면 버튼 대신 매뉴얼로 안내한다.</summary>
        public string SdkUpmInstallId { get; set; }

        /// <summary>Assets/로 설치된 SDK를 찾을 때 쓰는 타입 이름 (어셈블리 한정 이름).</summary>
        public string SdkProbeTypeName { get; set; }

        /// <summary>제공사 설정 에셋 타입 (어셈블리 한정 이름). 제공사 어셈블리가 컴파일됐을 때만 찾을 수 있다.</summary>
        public string SettingsTypeName { get; set; }

        /// <summary>카테고리 패키지 기준 매뉴얼 경로. 예: "Documentation~/providers/admob.md".</summary>
        public string ManualPath { get; set; }

        /// <summary>테스트용 제공사. 설정 창에서 따로 표시한다.</summary>
        public bool IsTestOnly { get; set; }

        public Type ResolveSettingsType()
        {
            if (string.IsNullOrEmpty(SettingsTypeName)) return null;
            var type = Type.GetType(SettingsTypeName, false);
            return type != null && typeof(ProviderSettings).IsAssignableFrom(type) ? type : null;
        }

        public bool IsSdkTypePresent()
        {
            return !string.IsNullOrEmpty(SdkProbeTypeName) && Type.GetType(SdkProbeTypeName, false) != null;
        }
    }

    /// <summary>카테고리 패키지의 Editor 어셈블리가 구현한다. 설정 창이 TypeCache로 찾는다.</summary>
    public interface IProviderCatalogSource
    {
        string CategoryId { get; }

        IEnumerable<ProviderDescriptor> GetProviders();
    }

    /// <summary>
    /// SDK에 묶인 편집 기능. 제공사의 Editor 어셈블리(제공사 런타임과 같은 조건부 컴파일)에서 구현한다.
    /// 예: GoogleMobileAdsSettings 찾기, 앱 ID 불일치 경고와 반영.
    /// </summary>
    public interface IProviderEditorExtension
    {
        string CategoryId { get; }

        string ProviderId { get; }

        /// <summary>제공사 화면의 "SDK 설정 파일" 영역을 그린다. settings는 null일 수 있다.</summary>
        void DrawSdkSection(ProviderSettings settings);

        /// <summary>프로젝트 설정 검사. 문제가 있으면 안내 문장을 돌려준다.</summary>
        IEnumerable<string> Validate(ProviderSettings settings);
    }

    public static class ProviderCatalog
    {
        public static List<ProviderDescriptor> GetProviders(string categoryId)
        {
            var list = new List<ProviderDescriptor>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<IProviderCatalogSource>())
            {
                if (type.IsAbstract || type.IsInterface) continue;
                if (!(Activator.CreateInstance(type) is IProviderCatalogSource source)) continue;
                if (source.CategoryId != categoryId) continue;

                foreach (var descriptor in source.GetProviders())
                {
                    if (descriptor != null) list.Add(descriptor);
                }
            }

            return list;
        }

        public static IProviderEditorExtension FindExtension(string categoryId, string providerId)
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<IProviderEditorExtension>())
            {
                if (type.IsAbstract || type.IsInterface) continue;
                if (!(Activator.CreateInstance(type) is IProviderEditorExtension extension)) continue;
                if (extension.CategoryId == categoryId && extension.ProviderId == providerId) return extension;
            }

            return null;
        }
    }
}
