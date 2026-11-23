using System;
using System.Collections.Generic;
using Frenil.PlatformServices.Editor;
using UnityEditor;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase.UnityIap.Editor
{
    /// <summary>
    /// 설정 창의 Unity IAP "SDK 설정" 영역. Unity IAP 5는 상품 목록을 코드로 받으므로 별도 SDK 설정 파일이 없다.
    /// 상품 목록 점검, 샘플 상품 채우기, Unity IAP 프로젝트 설정 열기를 제공한다.
    /// </summary>
    internal sealed class UnityIapEditorExtension : IProviderEditorExtension
    {
        private const string ProjectSettingsPath = "Project/Services/In-App Purchasing";

        public string CategoryId => PurchaseCategory.Id;

        public string ProviderId => UnityIapPurchaseProvider.Id;

        public void DrawSdkSection(ProviderSettings settings)
        {
            var iap = settings as UnityIapSettings;

            EditorGUILayout.HelpBox(
                "Unity IAP 5는 상품 목록을 이 설정 에셋에서 코드로 넘깁니다. 에디터에서는 IAP 가짜 스토어 창이 결제를 흉내 냅니다. " +
                "Android 실결제 테스트는 Google Play Console의 라이선스 테스터와 내부 테스트 트랙이 필요합니다(매뉴얼 참고).",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("IAP 프로젝트 설정 열기", GUILayout.Width(170f)))
                {
                    SettingsService.OpenProjectSettings(ProjectSettingsPath);
                }

                using (new EditorGUI.DisabledScope(iap == null))
                {
                    if (GUILayout.Button("샘플 상품 채우기", GUILayout.Width(130f)) &&
                        (iap.Products.Count == 0 ||
                         EditorUtility.DisplayDialog("샘플 상품 채우기", "지금 상품 목록을 지우고 gem_100, starter_pack, remove_ads로 바꿉니다.", "바꾸기", "취소")))
                    {
                        Undo.RecordObject(iap, "Fill Unity IAP sample products");
                        iap.FillSampleProducts();
                        EditorUtility.SetDirty(iap);
                        AssetDatabase.SaveAssetIfDirty(iap);
                    }
                }
            }

            if (iap == null) return;
            EditorGUILayout.LabelField("상품 수", iap.Products.Count.ToString());
        }

        public IEnumerable<string> Validate(ProviderSettings settings)
        {
            if (!(settings is UnityIapSettings iap)) yield break;

            if (iap.Products.Count == 0)
            {
                yield return "상품이 없습니다. 테스트라면 'SDK 설정' 영역의 '샘플 상품 채우기'를 누르세요.";
                yield break;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var product in iap.Products)
            {
                var id = product?.Id?.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    yield return "상품 ID가 비어 있는 항목이 있습니다.";
                    continue;
                }

                if (!seen.Add(id)) yield return $"상품 ID '{id}'가 두 번 들어 있습니다.";
            }
        }
    }
}
