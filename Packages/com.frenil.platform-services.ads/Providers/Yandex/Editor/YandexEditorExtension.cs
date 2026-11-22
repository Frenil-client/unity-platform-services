using System.Collections.Generic;
using Frenil.PlatformServices.Editor;
using UnityEditor;
using UnityEngine;

namespace Frenil.PlatformServices.Ads.Yandex.Editor
{
    /// <summary>
    /// 설정 창의 Yandex "SDK 설정 파일" 영역. Yandex는 앱 ID나 SDK 키, 별도 설정 파일이 없다.
    /// 대신 데모 광고 단위 채우기와 Android Target API(31 이상) 검사를 둔다.
    /// </summary>
    internal sealed class YandexEditorExtension : IProviderEditorExtension
    {
        private const int MinTargetApi = 31;

        public string CategoryId => AdsCategory.Id;

        public string ProviderId => YandexAdProvider.Id;

        public void DrawSdkSection(ProviderSettings settings)
        {
            var yandex = settings as YandexAdsSettings;

            EditorGUILayout.LabelField(
                "Yandex는 앱 ID, SDK 키, SDK 설정 파일이 없습니다. 광고 위치별 광고 단위 ID만 있으면 됩니다. " +
                "에디터에서는 광고를 표시하지 않아 기기나 에뮬레이터에서 확인합니다.",
                EditorStyles.wordWrappedMiniLabel);

            using (new EditorGUI.DisabledScope(yandex == null))
            {
                if (GUILayout.Button("데모 ID 채우기", GUILayout.Width(130f)))
                {
                    Undo.RecordObject(yandex, "Fill Yandex demo ids");
                    yandex.FillDemoValues();
                    EditorUtility.SetDirty(yandex);
                    AssetDatabase.SaveAssetIfDirty(yandex);
                }
            }

            var target = (int)PlayerSettings.Android.targetSdkVersion;
            var label = target == 0 ? "자동 (설치된 최고 API)" : target.ToString();
            EditorGUILayout.LabelField("Android Target API", label);
        }

        public IEnumerable<string> Validate(ProviderSettings settings)
        {
            if (!(settings is YandexAdsSettings yandex)) yield break;

            if (yandex.Placements.Count == 0)
            {
                yield return "광고 위치가 없습니다. 테스트라면 'SDK 설정 파일' 영역의 '데모 ID 채우기'를 누르세요.";
            }

            if (!yandex.ForceDemoAdUnits)
            {
                foreach (var placement in yandex.Placements)
                {
                    if (placement != null && string.IsNullOrWhiteSpace(placement.AndroidAdUnitId))
                    {
                        yield return $"광고 위치 '{placement.Name}'의 Android 광고 단위 ID가 비어 있습니다.";
                    }
                }
            }

            var target = (int)PlayerSettings.Android.targetSdkVersion;
            if (target != 0 && target < MinTargetApi)
            {
                yield return $"Android Target API가 {target}입니다. Yandex는 {MinTargetApi} 이상을 요구합니다.";
            }
        }
    }
}
