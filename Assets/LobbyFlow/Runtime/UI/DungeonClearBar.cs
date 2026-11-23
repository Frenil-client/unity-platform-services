using System;
using Frenil.PlatformServices;
using LobbyFlow.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 던전 아래쪽의 클리어 버튼(전투 대신). 누르면 서버가 보상을 주고, 클리어를 기록하고(분석), 업적을 준다.
    /// 앱에 내장된 Resources 프리팹이라 원격 챕터 콘텐츠(번들)를 바꾸지 않는다. 던전 화면이 열 때 만든다.
    /// </summary>
    public sealed class DungeonClearBar : MonoBehaviour
    {
        public const string ResourcePath = "DungeonClearBar";

        [SerializeField] private Button _clearButton;
        [SerializeField] private TMP_Text _label;

        private string _chapterId;
        private bool _busy;
        private bool _cleared;

        private void Awake() => _clearButton.onClick.AddListener(Clear);

        /// <summary>던전 씬에 클리어 바를 만든다. 프리팹이 없으면(빌드에서 빠짐) 아무것도 하지 않는다.</summary>
        public static DungeonClearBar Create(string chapterId, GameObject owner)
        {
            var prefab = Resources.Load<DungeonClearBar>(ResourcePath);
            if (prefab == null) return null;

            var bar = Instantiate(prefab);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(bar.gameObject, owner.scene);
            bar._chapterId = chapterId;
            bar._label.text = "적을 모두 물리쳤다면 클리어를 눌러 보상을 받으세요.";
            return bar;
        }

        private async void Clear()
        {
            if (_busy || _cleared) return;
            _busy = true;
            _clearButton.interactable = false;
            try
            {
                var result = await GamePlatform.ClearStageAsync(_chapterId);
                if (this == null) return;

                if (result.IsSuccess)
                {
                    _cleared = true;
                    _label.text = $"클리어! 보석 {result.Value}개를 받았습니다.";
                    _clearButton.GetComponentInChildren<TMP_Text>(true).text = "클리어함";
                    MessageToast.Show($"클리어 보상: 보석 {result.Value}개");
                    return;
                }

                _label.text = result.Error.Kind == ErrorKind.Network
                    ? "서버에 연결할 수 없어 보상을 받지 못했습니다. 다시 눌러 주세요."
                    : "보상을 받지 못했습니다.";
                _clearButton.interactable = true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null) _clearButton.interactable = true;
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
