using System.Collections.Generic;
using Frenil.PlatformServices.Editor;
using UnityEditor;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.AdMob.Editor
{
    /// <summary>
    /// 설정 창의 AdMob "SDK 설정 파일" 영역.
    /// GoogleMobileAdsSettings는 플러그인 내부(internal) 타입이라 에셋을 SerializedObject로 읽고 쓴다.
    /// 필드 이름은 GMA Unity 플러그인 11.7.0 기준이다.
    /// </summary>
    internal sealed class AdMobEditorExtension : IProviderEditorExtension
    {
        private const string SdkSettingsPath = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
        private const string AndroidAppIdField = "adMobAndroidAppId";
        private const string IosAppIdField = "adMobIOSAppId";

        public string CategoryId => AdsCategory.Id;

        public string ProviderId => AdMobAdProvider.Id;

        public void DrawSdkSection(ProviderSettings settings)
        {
            var adMob = settings as AdMobSettings;
            var sdkSettings = LoadSdkSettings();

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.ObjectField("GoogleMobileAdsSettings", sdkSettings, typeof(ScriptableObject), false);
            }

            if (sdkSettings == null)
            {
                EditorGUILayout.HelpBox(
                    $"{SdkSettingsPath}가 없습니다. 메뉴 Assets > Google Mobile Ads > Settings...를 한 번 열면 만들어집니다.",
                    MessageType.Warning);
                return;
            }

            var serialized = new SerializedObject(sdkSettings);
            var sdkAndroid = serialized.FindProperty(AndroidAppIdField);
            var sdkIos = serialized.FindProperty(IosAppIdField);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("SDK 설정 파일 선택", GUILayout.Width(150f)))
                {
                    Selection.activeObject = sdkSettings;
                    EditorGUIUtility.PingObject(sdkSettings);
                }

                using (new EditorGUI.DisabledScope(adMob == null))
                {
                    if (GUILayout.Button("테스트 ID 채우기", GUILayout.Width(130f)))
                    {
                        Undo.RecordObject(adMob, "Fill AdMob test ids");
                        adMob.FillTestValues();
                        EditorUtility.SetDirty(adMob);
                        AssetDatabase.SaveAssetIfDirty(adMob);
                    }
                }
            }

            if (sdkAndroid == null || sdkIos == null)
            {
                EditorGUILayout.HelpBox(
                    "GoogleMobileAdsSettings의 앱 ID 필드를 찾지 못했습니다. 플러그인 버전이 바뀌었을 수 있습니다. 매뉴얼의 '문제 해결'을 보세요.",
                    MessageType.Error);
                return;
            }

            EditorGUILayout.LabelField("SDK Android 앱 ID", string.IsNullOrEmpty(sdkAndroid.stringValue) ? "(비어 있음)" : sdkAndroid.stringValue);
            EditorGUILayout.LabelField("SDK iOS 앱 ID", string.IsNullOrEmpty(sdkIos.stringValue) ? "(비어 있음)" : sdkIos.stringValue);

            if (adMob == null) return;

            var mismatch = adMob.AndroidAppId != sdkAndroid.stringValue || adMob.IosAppId != sdkIos.stringValue;
            if (!mismatch) return;

            EditorGUILayout.HelpBox("이 창의 앱 ID와 SDK 설정 파일의 앱 ID가 다릅니다. 기준은 이 창(AdMobSettings)입니다.", MessageType.Warning);
            if (GUILayout.Button("SDK 설정에 반영", GUILayout.Width(150f)))
            {
                sdkAndroid.stringValue = adMob.AndroidAppId ?? string.Empty;
                sdkIos.stringValue = adMob.IosAppId ?? string.Empty;
                serialized.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(sdkSettings);
            }
        }

        public IEnumerable<string> Validate(ProviderSettings settings)
        {
            if (!(settings is AdMobSettings adMob)) yield break;

            if (string.IsNullOrWhiteSpace(adMob.AndroidAppId))
            {
                yield return "Android 앱 ID가 비어 있습니다. 테스트라면 'SDK 설정 파일' 영역의 '테스트 ID 채우기'를 누르세요.";
            }

            if (adMob.Placements.Count == 0)
            {
                yield return "광고 위치가 없습니다. 게임이 쓰는 위치 이름(예: reward_daily)과 광고 단위 ID를 추가하세요.";
            }

            if (!adMob.ForceTestAdUnits)
            {
                foreach (var placement in adMob.Placements)
                {
                    if (placement != null && string.IsNullOrWhiteSpace(placement.AndroidAdUnitId))
                    {
                        yield return $"광고 위치 '{placement.Name}'의 Android 광고 단위 ID가 비어 있습니다.";
                    }
                }
            }

            var sdkSettings = LoadSdkSettings();
            if (sdkSettings == null)
            {
                yield return "GoogleMobileAdsSettings가 없습니다. Android 빌드에 앱 ID가 들어가지 않습니다.";
                yield break;
            }

            var sdkAndroid = new SerializedObject(sdkSettings).FindProperty(AndroidAppIdField);
            if (sdkAndroid != null && sdkAndroid.stringValue != adMob.AndroidAppId)
            {
                yield return "SDK 설정 파일의 Android 앱 ID가 이 창과 다릅니다. 'SDK 설정에 반영'을 누르세요.";
            }
        }

        private static ScriptableObject LoadSdkSettings()
        {
            return AssetDatabase.LoadAssetAtPath<ScriptableObject>(SdkSettingsPath);
        }
    }
}
