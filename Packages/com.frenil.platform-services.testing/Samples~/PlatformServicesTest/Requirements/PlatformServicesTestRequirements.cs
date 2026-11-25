using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace PlatformServicesSample.Editor
{
    /// <summary>
    /// 테스트 씬에 필요한 패키지를 본다. 이 어셈블리는 아무것도 참조하지 않아 패키지가 빠져도 컴파일된다.
    /// 샘플 본체(PlatformServices.Sample)는 UISystem이 있을 때만 컴파일한다. 카테고리는 없어도 되고, 없는 카테고리는 테스트 화면에서 버튼이 꺼진다.
    /// UISystem이 없으면 에디터를 켤 때 한 번 알린다. 메뉴는 빠진 UISystem과 카테고리를 한꺼번에 설치한다.
    /// </summary>
    [InitializeOnLoad]
    internal static class PlatformServicesTestRequirements
    {
        private const string LogPrefix = "[PlatformServicesTest]";
        private const string TestingPackage = "com.frenil.platform-services.testing";
        private const string UISystemPackage = "com.frenil.uisystem";
        private const string UISystemUrl = "https://github.com/Frenil-client/unity-ui-system.git?path=/Assets/UISystem#v0.3.1";
        private const string ReportedKey = "PlatformServicesTest.RequirementsReported";

        private static readonly (string Name, string Label)[] Required =
        {
            ("com.frenil.platform-services.auth", "계정"),
            ("com.frenil.platform-services.analytics", "분석"),
            ("com.frenil.platform-services.ads", "광고"),
            ("com.frenil.platform-services.purchase", "결제"),
            ("com.frenil.platform-services.cloudsave", "저장"),
            ("com.frenil.platform-services.achievements", "업적"),
            ("com.frenil.platform-services.content", "리소스"),
            (UISystemPackage, "UISystem"),
        };

        static PlatformServicesTestRequirements()
        {
            EditorApplication.delayCall += () =>
            {
                if (SessionState.GetBool(ReportedKey, false)) return;
                SessionState.SetBool(ReportedKey, true);
                Report(false);
            };
        }

        [MenuItem("Tools/Platform Services/테스트 씬 필요 패키지 확인")]
        private static void CheckMenu() => Report(true);

        [MenuItem("Tools/Platform Services/테스트 씬 필요 패키지 설치")]
        private static void InstallMenu()
        {
            var missing = Missing();
            if (missing.Count == 0)
            {
                Debug.Log($"{LogPrefix} 테스트 씬에 필요한 패키지가 모두 있습니다.");
                return;
            }

            var ids = new List<string>();
            var manual = new List<string>();
            foreach (var (name, label) in missing)
            {
                var id = InstallId(name);
                if (id != null) ids.Add(id);
                else manual.Add($"{label} ({name})");
            }

            if (manual.Count > 0)
            {
                Debug.LogWarning($"{LogPrefix} testing 패키지를 Git 주소로 설치하지 않아 설치 주소를 만들 수 없습니다. 직접 설치하세요: {string.Join(", ", manual)}");
            }

            if (ids.Count == 0) return;
            if (!EditorUtility.DisplayDialog("테스트 씬 필요 패키지 설치", "다음 패키지를 설치합니다.\n\n" + string.Join("\n", ids), "설치", "취소")) return;

            Client.AddAndRemove(ids.ToArray());
            Debug.Log($"{LogPrefix} 설치 요청: {string.Join(", ", ids)}");
        }

        private static void Report(bool verbose)
        {
            var missing = Missing();
            if (missing.Count == 0)
            {
                if (verbose) Debug.Log($"{LogPrefix} 테스트 씬에 필요한 패키지가 모두 있습니다.");
                return;
            }

            var categories = string.Join(", ", missing.Where(m => m.Name != UISystemPackage).Select(m => m.Label));
            if (missing.Any(m => m.Name == UISystemPackage))
            {
                Debug.LogWarning(
                    $"{LogPrefix} UISystem 패키지가 없어 테스트 씬 코드를 컴파일하지 않았습니다. " +
                    "Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 설치로 설치합니다. 그 전에는 씬의 화면 컴포넌트가 Missing Script로 보입니다." +
                    (categories.Length > 0 ? $" 적용되지 않은 카테고리({categories})는 테스트 화면에서 버튼이 꺼집니다." : string.Empty));
                return;
            }

            if (verbose) Debug.Log($"{LogPrefix} 적용되지 않은 카테고리: {categories}. 테스트 화면에서 버튼이 꺼집니다. Window ▸ Frenil ▸ Platform Services 또는 이 메뉴의 설치로 적용합니다.");
        }

        private static List<(string Name, string Label)> Missing()
        {
            var installed = new HashSet<string>(PackageInfo.GetAllRegisteredPackages().Select(p => p.name));
            return Required.Where(r => !installed.Contains(r.Name)).ToList();
        }

        /// <summary>카테고리는 testing 패키지와 같은 저장소, 같은 리비전에서 path만 바꾼다. Git 설치가 아니면 null.</summary>
        private static string InstallId(string name)
        {
            if (name == UISystemPackage) return UISystemUrl;

            var testing = PackageInfo.FindForAssetPath($"Packages/{TestingPackage}");
            if (testing == null || testing.source != PackageSource.Git) return null;

            var url = testing.packageId.Substring(testing.name.Length + 1);
            return url.Contains(TestingPackage) ? $"{name}@{url.Replace(TestingPackage, name)}" : null;
        }
    }
}
