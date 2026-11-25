using System;
using AddressablesDelivery.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ProjectBuild.Editor
{
    /// <summary>
    /// 앱을 골라 개발 플레이어를 만드는 CI 진입점. 이 프로젝트에는 앱이 둘 있다.
    /// <list type="bullet">
    /// <item><c>lobby-demo</c>: Boot → Lobby 데모 게임(Addressables 패치, 플랫폼 서비스 체험). 파일 이름 LobbyDemo.</item>
    /// <item><c>platform-test</c>: 플랫폼 서비스 테스트 씬(엣지케이스 시나리오). 파일 이름 PlatformTest.
    /// 같은 기기에 둘 다 설치할 수 있게 패키지 이름 끝에 <c>.platformtest</c>를 붙인다.</item>
    /// </list>
    /// 빌드 동안만 빌드 씬 목록과 이름을 바꾸고, 끝나면 되돌린다.
    /// <c>Unity -batchmode -nographics -projectPath . -buildTarget Android -executeMethod ProjectBuild.Editor.AppBuild.Player -app lobby-demo</c>
    /// 처럼 부른다. 메서드가 직접 종료하므로 <c>-quit</c> 는 붙이지 않는다.
    /// </summary>
    public static class AppBuild
    {
        private const string LogPrefix = "[AppBuild]";

        private sealed class App
        {
            public string Id;
            public string FileName;
            public string[] Scenes;

            public string[] ResolveScenes() => Scenes ?? new[] { TestingSample.ScenePath };
            public string ProductSuffix;
            public string IdentifierSuffix;
        }

        private static readonly App[] Apps =
        {
            new()
            {
                Id = "lobby-demo",
                FileName = "LobbyDemo",
                Scenes = new[] { "Assets/LobbyFlow/Scenes/Boot.unity", "Assets/LobbyFlow/Scenes/Lobby.unity" },
            },
            new()
            {
                Id = "platform-test",
                FileName = "PlatformTest",
                // testing 패키지 샘플의 사본(TestingSample). 경로에 패키지 버전이 들어가 빌드 때 정한다.
                ProductSuffix = " Platform Test",
                IdentifierSuffix = ".platformtest",
            },
        };

        /// <summary>
        /// <c>-app lobby-demo|platform-test</c>(기본 lobby-demo). 현재 플랫폼(-buildTarget)의 개발 빌드.
        /// <c>-profile Steam</c>처럼 Profiles 폴더의 프로필 이름을 주면 빌드 동안만 설정 에셋의 그 플랫폼 칸을 바꾸고, 파일 이름 끝에 프로필 이름을 붙인다.
        /// </summary>
        public static void Player()
        {
            bool ok;
            try
            {
                ok = Build(Arg("app", "lobby-demo"), Arg("profile", null));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ok = false;
            }

            Debug.Log($"{LogPrefix} {(ok ? "성공" : "실패")}");
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>현재 플랫폼(Build Profiles에서 고른 것)으로 플랫폼 서비스 테스트 앱을 만든다. WebGL은 Builds/WebGL/PlatformTest.</summary>
        [MenuItem("Tools/App Build/플랫폼 서비스 테스트 앱 (현재 플랫폼)")]
        private static void BuildPlatformTestMenu() => Build("platform-test");

        /// <summary>Steam 프로필(계정, 업적, Steam Cloud가 steam)로 Windows 테스트 앱을 만든다. Builds/Windows/PlatformTestSteam.</summary>
        [MenuItem("Tools/App Build/플랫폼 서비스 테스트 앱 (Windows, Steam 프로필)")]
        private static void BuildPlatformTestSteamMenu() => Build("platform-test", "Steam");

        private const string ProfileFolder = "Assets/PlatformServices/Profiles";
        private const string ConfigPath = "Assets/PlatformServices/Resources/PlatformServicesConfig.asset";

        /// <summary>에디터에서 부를 때. 결과 경로를 로그에 남긴다. profileName이 있으면 빌드 동안만 그 프로필을 현재 플랫폼 칸에 넣는다.</summary>
        public static bool Build(string appId, string profileName = null)
        {
            if (string.IsNullOrEmpty(profileName)) return BuildApp(appId, null);

            var profile = AssetDatabase.LoadAssetAtPath<Frenil.PlatformServices.PlatformServicesProfile>($"{ProfileFolder}/{profileName}.asset");
            var config = AssetDatabase.LoadAssetAtPath<Frenil.PlatformServices.PlatformServicesConfig>(ConfigPath);
            var slot = EditorUserBuildSettings.activeBuildTarget switch
            {
                BuildTarget.Android => "android",
                BuildTarget.StandaloneWindows64 => "windows",
                BuildTarget.WebGL => "webGL",
                _ => null,
            };
            if (profile == null || config == null || slot == null)
            {
                Debug.LogError($"{LogPrefix} -profile {profileName}: {(profile == null ? $"{ProfileFolder}/{profileName}.asset 없음" : config == null ? $"{ConfigPath} 없음" : "이 플랫폼에 프로필 칸이 없음")}");
                return false;
            }

            // 빌드가 에셋을 다시 읽으면 들고 있던 객체 참조가 끊긴다. 원래 값은 경로로 들고 있다가 빌드 뒤 다시 읽는다.
            var originalPath = AssetDatabase.GetAssetPath(new SerializedObject(config).FindProperty(slot).objectReferenceValue);
            try
            {
                SetSlot(slot, profile);
                Debug.Log($"{LogPrefix} 프로필: {slot} = {profileName}");
                return BuildApp(appId, profileName);
            }
            finally
            {
                SetSlot(slot, string.IsNullOrEmpty(originalPath) ? null : AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(originalPath));
            }
        }

        private static void SetSlot(string slot, UnityEngine.Object profile)
        {
            var serialized = new SerializedObject(AssetDatabase.LoadAssetAtPath<Frenil.PlatformServices.PlatformServicesConfig>(ConfigPath));
            serialized.FindProperty(slot).objectReferenceValue = profile;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        private static bool BuildApp(string appId, string fileSuffix)
        {
            var app = Array.Find(Apps, a => a.Id == appId);
            if (app == null)
            {
                Debug.LogError($"{LogPrefix} 알 수 없는 -app {appId}. lobby-demo 또는 platform-test.");
                return false;
            }

            var appScenes = app.ResolveScenes();
            foreach (var scene in appScenes)
            {
                if (System.IO.File.Exists(scene)) continue;
                Debug.LogError($"{LogPrefix} 씬이 없다: {scene}. 테스트 씬이면 Tools ▸ Platform Services ▸ 테스트 샘플 다시 가져오기(CI는 ci/import-samples.ps1).");
                return false;
            }

            var target = EditorUserBuildSettings.activeBuildTarget;
            var namedTarget = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));

            var scenes = EditorBuildSettings.scenes;
            var productName = PlayerSettings.productName;
            var identifier = PlayerSettings.GetApplicationIdentifier(namedTarget);
            try
            {
                EditorBuildSettings.scenes = Array.ConvertAll(appScenes, path => new EditorBuildSettingsScene(path, true));
                if (!string.IsNullOrEmpty(app.ProductSuffix)) PlayerSettings.productName = productName + app.ProductSuffix;
                if (!string.IsNullOrEmpty(app.IdentifierSuffix)) PlayerSettings.SetApplicationIdentifier(namedTarget, identifier + app.IdentifierSuffix);
                Debug.Log($"{LogPrefix} {app.Id}: 씬 {string.Join(", ", appScenes)}, 이름 {PlayerSettings.productName}, 패키지 {PlayerSettings.GetApplicationIdentifier(namedTarget)}");

                string path;
                var ok = target switch
                {
                    BuildTarget.Android => PlayerBuild.BuildAndroidDevelopment(false, out path, app.FileName + fileSuffix),
                    BuildTarget.StandaloneWindows64 => PlayerBuild.BuildWindowsDevelopment(out path, app.FileName + fileSuffix),
                    BuildTarget.WebGL => BuildWebGL(app, out path),
                    _ => NotSupported(target, out path),
                };

                if (ok) Debug.Log($"{LogPrefix} {app.Id} 빌드: {path}");
                return ok;
            }
            finally
            {
                // 빌드 씬 목록과 이름은 프로젝트 파일이다. 빌드 중 저장됐어도 원래대로 다시 저장한다.
                EditorBuildSettings.scenes = scenes;
                PlayerSettings.productName = productName;
                PlayerSettings.SetApplicationIdentifier(namedTarget, identifier);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>
        /// WebGL은 플랫폼 서비스 테스트 앱만 만든다(로비 데모는 CCD 원격 콘텐츠를 쓴다). 결과 폴더는 Builds/WebGL/&lt;이름&gt;.
        /// GitHub Pages는 Content-Encoding 헤더를 줄 수 없어, gzip 압축에 압축 풀기 대체(decompressionFallback)를 켠다.
        /// 공개 데모라 개발 빌드가 아니다. 바꾼 PlayerSettings는 빌드 뒤 되돌린다.
        /// </summary>
        private static bool BuildWebGL(App app, out string path)
        {
            path = null;
            if (app.Id != "platform-test")
            {
                Debug.LogError($"{LogPrefix} WebGL 은 platform-test 만 만든다");
                return false;
            }

            path = $"Builds/WebGL/{app.FileName}";
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = app.ResolveScenes(),
                    locationPathName = path,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                });

                var summary = report.summary;
                if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                {
                    Debug.LogError($"{LogPrefix} WebGL 빌드 실패({summary.result}): 오류 {summary.totalErrors}개");
                    return false;
                }

                Debug.Log($"{LogPrefix} WebGL 빌드 완료 ({summary.totalTime.TotalSeconds:0.0}초, {summary.totalSize / (1024f * 1024f):0.0}MB)");
                return true;
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                // Input System 이 빌드 동안 바꾼 preloadedAssets 를 디스크에서도 되돌린다(PlayerBuild 와 같다).
                EditorUtility.SetDirty(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            }
        }

        private static bool NotSupported(BuildTarget target, out string path)
        {
            path = null;
            Debug.LogError($"{LogPrefix} {target} 플레이어 빌드는 아직 없다");
            return false;
        }

        /// <summary>명령줄의 <c>-이름 값</c>. 없으면 기본값.</summary>
        private static string Arg(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-" + name)
                    return args[i + 1];
            }

            return fallback;
        }
    }
}
