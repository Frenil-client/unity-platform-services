using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>
    /// 빌드 동안만 설정 에셋(<see cref="PlatformServicesConfig"/>)에서 빌드 대상이 아닌 플랫폼 칸과 에디터 칸을 비운다.
    /// Resources의 설정 에셋이 모든 프로필을 참조하면 다른 플랫폼의 SDK 설정 에셋까지 빌드에 들어가,
    /// 그 플랫폼에만 있는 스크립트(예: Windows 빌드의 AdMob 설정)가 실행 때 "스크립트 없음" 오류를 낸다.
    /// 빌드가 끝나면 되돌린다. 빌드가 실패해 되돌리지 못했으면 다음 에디터 로드 때 되돌린다(Library의 백업 파일).
    /// </summary>
    [InitializeOnLoad]
    internal sealed class ConfigBuildStrip : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private static readonly string BackupPath = Path.Combine("Library", "PlatformServicesConfigBuildStrip.json");
        private static readonly string[] Slots = { "editorOverride", "android", "windows", "webGL" };

        [Serializable]
        private sealed class Backup
        {
            public string[] configGuids;
            public string[] slotGuids; // config마다 Slots 순서로 이어 붙인다.
        }

        static ConfigBuildStrip() => EditorApplication.delayCall += Restore;

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            var keep = SlotOf(report.summary.platform);
            var configGuids = AssetDatabase.FindAssets($"t:{nameof(PlatformServicesConfig)}");
            var backup = new Backup { configGuids = configGuids, slotGuids = new string[configGuids.Length * Slots.Length] };

            for (var c = 0; c < configGuids.Length; c++)
            {
                var serialized = Load(configGuids[c]);
                if (serialized == null) continue;

                for (var s = 0; s < Slots.Length; s++)
                {
                    var property = serialized.FindProperty(Slots[s]);
                    backup.slotGuids[c * Slots.Length + s] = property.objectReferenceValue == null
                        ? string.Empty
                        : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(property.objectReferenceValue));
                    if (Slots[s] != keep) property.objectReferenceValue = null;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            File.WriteAllText(BackupPath, JsonUtility.ToJson(backup));
            AssetDatabase.SaveAssets();
        }

        public void OnPostprocessBuild(BuildReport report) => Restore();

        private static void Restore()
        {
            if (!File.Exists(BackupPath)) return;

            var backup = JsonUtility.FromJson<Backup>(File.ReadAllText(BackupPath));
            for (var c = 0; c < backup.configGuids.Length; c++)
            {
                var serialized = Load(backup.configGuids[c]);
                if (serialized == null) continue;

                for (var s = 0; s < Slots.Length; s++)
                {
                    var guid = backup.slotGuids[c * Slots.Length + s];
                    serialized.FindProperty(Slots[s]).objectReferenceValue = string.IsNullOrEmpty(guid)
                        ? null
                        : AssetDatabase.LoadAssetAtPath<PlatformServicesProfile>(AssetDatabase.GUIDToAssetPath(guid));
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            AssetDatabase.SaveAssets();
            File.Delete(BackupPath);
        }

        private static SerializedObject Load(string guid)
        {
            var config = AssetDatabase.LoadAssetAtPath<PlatformServicesConfig>(AssetDatabase.GUIDToAssetPath(guid));
            return config == null ? null : new SerializedObject(config);
        }

        /// <summary>GetActiveProfile의 #if 분기와 같은 칸.</summary>
        private static string SlotOf(BuildTarget target) => target switch
        {
            BuildTarget.Android => "android",
            BuildTarget.WebGL => "webGL",
            BuildTarget.StandaloneWindows or BuildTarget.StandaloneWindows64 => "windows",
            _ => null,
        };
    }
}
