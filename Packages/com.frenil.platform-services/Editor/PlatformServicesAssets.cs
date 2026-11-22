using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>설정 창이 다루는 빌드 대상. 프로필 하나씩 대응한다.</summary>
    public enum ProfileTarget
    {
        Android = 0,
        Windows,
        WebGL,
    }

    /// <summary>설정, 프로필, 제공사 설정 에셋을 찾고 만든다.</summary>
    internal static class PlatformServicesAssets
    {
        public const string Root = "Assets/PlatformServices";
        public const string ConfigPath = Root + "/Resources/PlatformServicesConfig.asset";
        public const string ProfileFolder = Root + "/Profiles";
        public const string SettingsFolder = Root + "/Settings";

        public static PlatformServicesConfig FindConfig()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(PlatformServicesConfig)))
            {
                var config = AssetDatabase.LoadAssetAtPath<PlatformServicesConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (config != null) return config;
            }

            return null;
        }

        public static PlatformServicesConfig CreateConfig()
        {
            var config = ScriptableObject.CreateInstance<PlatformServicesConfig>();
            EnsureFolder(Path.GetDirectoryName(ConfigPath));
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            return config;
        }

        public static PlatformServicesProfile GetProfile(PlatformServicesConfig config, ProfileTarget target)
        {
            if (config == null) return null;
            switch (target)
            {
                case ProfileTarget.Android: return config.Android;
                case ProfileTarget.WebGL: return config.WebGL;
                default: return config.Windows;
            }
        }

        public static PlatformServicesProfile CreateProfile(PlatformServicesConfig config, ProfileTarget target)
        {
            var profile = ScriptableObject.CreateInstance<PlatformServicesProfile>();
            EnsureFolder(ProfileFolder);
            var path = AssetDatabase.GenerateUniqueAssetPath($"{ProfileFolder}/{target}.asset");
            AssetDatabase.CreateAsset(profile, path);

            var serialized = new SerializedObject(config);
            serialized.FindProperty(ConfigField(target)).objectReferenceValue = profile;
            serialized.ApplyModifiedProperties();

            AssetDatabase.SaveAssets();
            return profile;
        }

        public static ProfileTarget TargetFromActiveBuild()
        {
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.Android: return ProfileTarget.Android;
                case BuildTarget.WebGL: return ProfileTarget.WebGL;
                default: return ProfileTarget.Windows;
            }
        }

        public static NamedBuildTarget NamedTarget(ProfileTarget target)
        {
            switch (target)
            {
                case ProfileTarget.Android: return NamedBuildTarget.Android;
                case ProfileTarget.WebGL: return NamedBuildTarget.WebGL;
                default: return NamedBuildTarget.Standalone;
            }
        }

        public static string SettingsPath(string categoryId, string providerId)
        {
            return $"{SettingsFolder}/{categoryId}/{providerId}.asset";
        }

        public static ProviderSettings FindSettings(string categoryId, string providerId, Type settingsType)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ProviderSettings>(SettingsPath(categoryId, providerId));
            return asset != null && (settingsType == null || settingsType.IsInstanceOfType(asset)) ? asset : null;
        }

        public static ProviderSettings CreateSettings(string categoryId, string providerId, Type settingsType)
        {
            var path = SettingsPath(categoryId, providerId);
            EnsureFolder(Path.GetDirectoryName(path));
            var settings = (ProviderSettings)ScriptableObject.CreateInstance(settingsType);
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
            return settings;
        }

        // ---- 프로필 편집 ----

        public static List<ProviderEntry> GetEntries(PlatformServicesProfile profile, string categoryId)
        {
            return new List<ProviderEntry>(profile.GetProviders(categoryId));
        }

        public static int IndexOf(List<ProviderEntry> entries, string providerId)
        {
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].ProviderId == providerId) return i;
            }

            return -1;
        }

        public static void SetEntries(PlatformServicesProfile profile, string categoryId, List<ProviderEntry> entries, string undoName)
        {
            Undo.RecordObject(profile, undoName);
            profile.SetProviders(categoryId, entries);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
        }

        // ---- 심볼 ----

        public static bool HasSymbol(ProfileTarget target, string symbol)
        {
            PlayerSettings.GetScriptingDefineSymbols(NamedTarget(target), out var defines);
            return Array.IndexOf(defines, symbol) >= 0;
        }

        public static void SetSymbol(ProfileTarget target, string symbol, bool enabled)
        {
            var named = NamedTarget(target);
            PlayerSettings.GetScriptingDefineSymbols(named, out var defines);
            var list = new List<string>(defines);
            list.Remove(symbol);
            if (enabled) list.Add(symbol);
            PlayerSettings.SetScriptingDefineSymbols(named, list.ToArray());
        }

        private static string ConfigField(ProfileTarget target)
        {
            switch (target)
            {
                case ProfileTarget.Android: return "android";
                case ProfileTarget.WebGL: return "webGL";
                default: return "windows";
            }
        }

        private static void EnsureFolder(string folder)
        {
            folder = folder.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
