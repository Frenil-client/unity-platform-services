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
                Scenes = new[] { "Assets/Sample/Scenes/PlatformServicesTest.unity" },
                ProductSuffix = " Platform Test",
                IdentifierSuffix = ".platformtest",
            },
        };

        /// <summary><c>-app lobby-demo|platform-test</c>(기본 lobby-demo). 현재 플랫폼(-buildTarget)의 개발 빌드.</summary>
        public static void Player()
        {
            bool ok;
            try
            {
                ok = Build(Arg("app", "lobby-demo"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                ok = false;
            }

            Debug.Log($"{LogPrefix} {(ok ? "성공" : "실패")}");
            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>에디터에서 부를 때. 결과 경로를 로그에 남긴다.</summary>
        public static bool Build(string appId)
        {
            var app = Array.Find(Apps, a => a.Id == appId);
            if (app == null)
            {
                Debug.LogError($"{LogPrefix} 알 수 없는 -app {appId}. lobby-demo 또는 platform-test.");
                return false;
            }

            var target = EditorUserBuildSettings.activeBuildTarget;
            var namedTarget = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));

            var scenes = EditorBuildSettings.scenes;
            var productName = PlayerSettings.productName;
            var identifier = PlayerSettings.GetApplicationIdentifier(namedTarget);
            try
            {
                EditorBuildSettings.scenes = Array.ConvertAll(app.Scenes, path => new EditorBuildSettingsScene(path, true));
                if (!string.IsNullOrEmpty(app.ProductSuffix)) PlayerSettings.productName = productName + app.ProductSuffix;
                if (!string.IsNullOrEmpty(app.IdentifierSuffix)) PlayerSettings.SetApplicationIdentifier(namedTarget, identifier + app.IdentifierSuffix);
                Debug.Log($"{LogPrefix} {app.Id}: 씬 {string.Join(", ", app.Scenes)}, 이름 {PlayerSettings.productName}, 패키지 {PlayerSettings.GetApplicationIdentifier(namedTarget)}");

                string path;
                var ok = target switch
                {
                    BuildTarget.Android => PlayerBuild.BuildAndroidDevelopment(false, out path, app.FileName),
                    BuildTarget.StandaloneWindows64 => PlayerBuild.BuildWindowsDevelopment(out path, app.FileName),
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
