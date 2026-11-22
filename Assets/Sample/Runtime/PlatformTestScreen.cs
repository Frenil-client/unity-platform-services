using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using UISystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace PlatformServicesSample
{
    /// <summary>
    /// 플랫폼 기능 테스트 씬의 주 화면. 카테고리별 상태를 보여 주고, 카테고리를 누르면 그 기능의 테스트 창을 연다.
    /// </summary>
    public sealed class PlatformTestScreen : UIScreen
    {
        [Serializable]
        private sealed class CategoryRow
        {
            public string CategoryId;
            public Button Button;
            public Text Label;
        }

        [SerializeField] private Text _header;
        [SerializeField] private Button _initializeButton;
        [SerializeField] private CategoryRow[] _categories = Array.Empty<CategoryRow>();

        private float _nextRefresh;
        private bool _initializing;

        private void Awake()
        {
            EnsureEventSystem();

            _initializeButton.onClick.AddListener(() => _ = InitializeAsync());

            foreach (var row in _categories)
            {
                var categoryId = row.CategoryId;
                row.Button.onClick.AddListener(() => _ = OpenCategoryAsync(categoryId));
            }
        }

        private async void Start()
        {
            var profile = PlatformServicesConfig.LoadActiveProfile();
            _header.text = profile == null
                ? "플랫폼 기능 테스트 · <color=#ffb74d>현재 빌드 대상의 프로필 없음</color>"
                : $"플랫폼 기능 테스트 · 프로필 {profile.name}";

            // 계정 카테고리가 아직 없으므로 샘플이 사용자 ID를 직접 채운다.
            PlatformServices.Player.SetPlayerId(SampleBackend.PlayerId);
            var rewards = PlatformAds.ConfigureRewards(SampleBackend.AdRewards);
            rewards.Granted += grant => SampleLog.Info($"대기 중이던 광고 보상 지급 확인: {grant.Amount} ({grant.WatchId})");

            await InitializeAsync();

            // 지난 실행에서 지급 확인을 못 받은 보상을 다시 보낸다 (SPEC 5.3 초기화 5단계).
            if (rewards.Pending.Count > 0)
            {
                SampleLog.Info($"대기 중인 광고 보상 {rewards.Pending.Count}건 다시 요청");
                var granted = await rewards.ProcessPendingAsync();
                SampleLog.Info($"대기 보상 처리 완료: {granted}건 지급 확인");
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.25f;

            foreach (var row in _categories)
            {
                row.Label.text = $"<b>{SampleCategories.NameOf(row.CategoryId)}</b>\n<size=22>{SampleCategories.Describe(row.CategoryId)}</size>";
            }
        }

        private async Awaitable InitializeAsync()
        {
            if (_initializing) return;
            _initializing = true;
            try
            {
                SampleLog.Info("초기화 시작");
                var result = await PlatformServices.InitializeAsync();
                if (result.IsSuccess) SampleLog.Info("초기화 완료");
                else SampleLog.Error("초기화 실패: " + result.Error);
            }
            catch (Exception e)
            {
                SampleLog.Error("초기화 예외: " + e.Message);
                Debug.LogException(e);
            }
            finally
            {
                _initializing = false;
            }
        }

        private static async Awaitable OpenCategoryAsync(string categoryId)
        {
            var manager = UIManager.Instance;
            if (manager == null)
            {
                SampleLog.Error("UIManager가 없습니다. Resources/UIBootstrap 설정을 확인하세요.");
                return;
            }

            try
            {
                if (categoryId == "ads")
                {
                    await manager.OpenAsync<AdsTestWindow>();
                    return;
                }

                var popup = await manager.OpenAsync<CategoryInfoPopup>();
                if (popup != null) popup.Show(categoryId);
            }
            catch (Exception e)
            {
                SampleLog.Error($"{SampleCategories.NameOf(categoryId)} 창 열기 실패: {e.Message}");
                Debug.LogException(e);
            }
        }

        /// <summary>버튼 입력에 필요하다. 없을 때 하나만 만들어 씬 전환에도 남긴다.</summary>
        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
            DontDestroyOnLoad(go);
        }
    }
}
