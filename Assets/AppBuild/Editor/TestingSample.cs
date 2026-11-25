using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectBuild.Editor
{
    /// <summary>
    /// 플랫폼 서비스 테스트 씬은 testing 패키지의 샘플(Samples~/PlatformServicesTest)이 원본이다.
    /// 이 개발 프로젝트는 Package Manager 가져오기와 같은 자리(Assets/Samples/…)에 사본을 두고 쓴다. 사본은 git에 올리지 않는다.
    /// 사본이 없으면 에디터를 켤 때 복사하고, 사본에서 고친 내용은 메뉴로 원본에 되돌린다.
    /// CI는 Unity를 켜기 전에 ci/import-samples.ps1로 같은 복사를 한다.
    /// </summary>
    [InitializeOnLoad]
    public static class TestingSample
    {
        private const string PackageName = "com.frenil.platform-services.testing";
        private const string SampleFolder = "PlatformServicesTest";
        private const string SampleDisplayName = "Platform Services Test";
        private const string LogPrefix = "[TestingSample]";

        /// <summary>원본에 되돌리지 않는 파일. 부팅 설정은 UISystem을 처음 쓰는 프로젝트에서만 샘플이 만든다.</summary>
        private static readonly string[] ExportSkip = { "Resources/UIBootstrap.asset", "Resources/UIBootstrap.asset.meta" };

        [Serializable]
        private sealed class PackageJson
        {
            public string displayName;
            public string version;
        }

        static TestingSample()
        {
            EditorApplication.delayCall += () =>
            {
                if (!Directory.Exists(ImportPath)) Import();
            };
        }

        private static string PackageRoot => $"Packages/{PackageName}";

        private static string SourcePath => $"{PackageRoot}/Samples~/{SampleFolder}";

        /// <summary>Package Manager가 샘플을 가져오는 자리: Assets/Samples/&lt;패키지 이름&gt;/&lt;버전&gt;/&lt;샘플 이름&gt;.</summary>
        public static string ImportPath
        {
            get
            {
                var package = JsonUtility.FromJson<PackageJson>(File.ReadAllText($"{PackageRoot}/package.json"));
                return $"Assets/Samples/{package.displayName}/{package.version}/{SampleDisplayName}";
            }
        }

        public static string ScenePath => $"{ImportPath}/Scenes/PlatformServicesTest.unity";

        [MenuItem("Tools/Platform Services/테스트 샘플 다시 가져오기")]
        private static void ImportMenu()
        {
            if (Directory.Exists(ImportPath) &&
                !EditorUtility.DisplayDialog("테스트 샘플 다시 가져오기", $"{ImportPath}를 패키지 원본으로 덮어씁니다. 사본에서 고치고 되돌리지 않은 내용은 사라집니다.", "덮어쓰기", "취소"))
                return;

            Import();
        }

        /// <summary>배치 모드에서 사본을 원본에 되돌리고 종료한다. <c>-executeMethod ProjectBuild.Editor.TestingSample.ExportAndExit</c></summary>
        public static void ExportAndExit()
        {
            AssetDatabase.SaveAssets();
            var changed = Mirror(ImportPath, SourcePath, ExportSkip);
            Debug.Log($"{LogPrefix} {ImportPath} → {SourcePath}: 파일 {changed}개 바꿈");
            EditorApplication.Exit(0);
        }

        [MenuItem("Tools/Platform Services/테스트 샘플을 패키지에 되돌리기")]
        private static void ExportMenu()
        {
            if (!Directory.Exists(ImportPath))
            {
                Debug.LogError($"{LogPrefix} 사본이 없습니다: {ImportPath}");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            AssetDatabase.SaveAssets();

            var changed = Mirror(ImportPath, SourcePath, ExportSkip);
            Debug.Log($"{LogPrefix} {ImportPath} → {SourcePath}: 파일 {changed}개 바꿈");
        }

        /// <summary>원본을 사본 자리에 그대로 복사한다(meta 포함이라 GUID가 같다).</summary>
        public static void Import()
        {
            if (!Directory.Exists(SourcePath))
            {
                Debug.LogError($"{LogPrefix} 샘플 원본이 없습니다: {SourcePath}");
                return;
            }

            var changed = Mirror(SourcePath, ImportPath, Array.Empty<string>());
            AssetDatabase.Refresh();
            Debug.Log($"{LogPrefix} {SourcePath} → {ImportPath}: 파일 {changed}개 바꿈");
        }

        /// <summary>to를 from과 같게 만든다. 내용이 다른 파일만 쓰고, from에 없는 파일은 지운다. skip은 양쪽 모두 건드리지 않는다.</summary>
        private static int Mirror(string from, string to, string[] skip)
        {
            var skipSet = new HashSet<string>(skip);
            var changed = 0;
            Directory.CreateDirectory(to);

            var wanted = new HashSet<string>();
            foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(from, file).Replace('\\', '/');
                if (skipSet.Contains(relative)) continue;
                wanted.Add(relative);

                var target = Path.Combine(to, relative);
                if (File.Exists(target) && SameBytes(file, target)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Copy(file, target, true);
                changed++;
            }

            foreach (var file in Directory.GetFiles(to, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(to, file).Replace('\\', '/');
                if (skipSet.Contains(relative) || wanted.Contains(relative)) continue;
                File.Delete(file);
                changed++;
            }

            // 비게 된 폴더를 지운다(깊은 폴더부터).
            var folders = new List<string>(Directory.GetDirectories(to, "*", SearchOption.AllDirectories));
            folders.Sort((a, b) => b.Length.CompareTo(a.Length));
            foreach (var folder in folders)
            {
                if (Directory.GetFileSystemEntries(folder).Length == 0) Directory.Delete(folder);
            }

            return changed;
        }

        private static bool SameBytes(string a, string b)
        {
            var infoA = new FileInfo(a);
            var infoB = new FileInfo(b);
            if (infoA.Length != infoB.Length) return false;
            var bytesA = File.ReadAllBytes(a);
            var bytesB = File.ReadAllBytes(b);
            for (var i = 0; i < bytesA.Length; i++)
            {
                if (bytesA[i] != bytesB[i]) return false;
            }

            return true;
        }
    }
}
