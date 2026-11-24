using System.IO;
using UISystem;
using UnityEditor;
using UnityEngine;

namespace PlatformServicesSample.Editor
{
    /// <summary>
    /// 샘플을 가져온 프로젝트에 UISystem 부팅 설정(Resources/UIBootstrap)이 없으면 샘플 것을 만든다.
    /// 이미 UISystem을 쓰는 프로젝트는 자기 부팅 설정을 그대로 두고, 그 프리팹 공급원에 SampleUIPrefabTable을 넣는다.
    /// </summary>
    [InitializeOnLoad]
    internal static class PlatformServicesTestSetup
    {
        private const string TemplateGuid = "53e18eae55f74e2292b3a2900ad0c586";
        private const string LogPrefix = "[PlatformServicesTest]";

        static PlatformServicesTestSetup()
        {
            EditorApplication.delayCall += () => EnsureUIBootstrap();
        }

        [MenuItem("Tools/Platform Services/테스트 씬 UI 부팅 설정 확인")]
        private static void EnsureUIBootstrapMenu()
        {
            if (!EnsureUIBootstrap()) Debug.Log($"{LogPrefix} Resources/UIBootstrap이 이미 있습니다: {ExistingBootstrapPath()}");
        }

        /// <summary>새로 만들었으면 true.</summary>
        private static bool EnsureUIBootstrap()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (ExistingBootstrapPath() != null) return false;

            var templatePath = AssetDatabase.GUIDToAssetPath(TemplateGuid);
            if (string.IsNullOrEmpty(templatePath)) return false;

            // 샘플 폴더/Settings/UIBootstrapTemplate.asset → 샘플 폴더/Resources/UIBootstrap.asset
            var sampleRoot = Path.GetDirectoryName(Path.GetDirectoryName(templatePath))?.Replace('\\', '/');
            var target = $"{sampleRoot}/Resources/UIBootstrap.asset";
            if (!AssetDatabase.CopyAsset(templatePath, target))
            {
                Debug.LogError($"{LogPrefix} {target}을 만들지 못했습니다. {templatePath}를 Resources 폴더에 UIBootstrap 이름으로 복사하세요.");
                return false;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"{LogPrefix} UISystem 부팅 설정이 없어 {target}을 만들었습니다.");
            return true;
        }

        private static string ExistingBootstrapPath()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(UIBootstrapSettings)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("/Resources/UIBootstrap.asset")) return path;
            }

            return null;
        }
    }
}
