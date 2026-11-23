using System;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.Purchase;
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

            // 분석: 이벤트 정의와 수집 동의 저장소. 동의는 분석 창에서 바꾼다(묻기 전이면 이벤트를 버린다).
            PlatformAnalytics.Configure(SampleAnalytics.CreateSchema(), SampleBackend.AnalyticsConsent);

            // 저장: 게임 데이터 형식(2, 형식 1 변환). 업적: 정의 목록. 둘 다 사용자별 기기 기록을 쓴다.
            PlatformCloudSave.Configure(SampleSaveData.CreateFormat(), SampleBackend.SaveSlots);
            PlatformAchievements.Configure(SampleSaveData.Achievements, SampleBackend.AchievementRecords);

            // 계정: 서비스 초기화 때 자동 로그인하고, 로그인 결과(게임 사용자 ID)를 PlatformServices.Player에 넣는다.
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);
            PlatformAuth.Service.UserChanged += user => SampleLog.Info(user == null ? "로그아웃됨" : $"로그인 사용자: {user}");
            var rewards = PlatformAds.ConfigureRewards(SampleBackend.AdRewards);
            rewards.Granted += grant => SampleLog.Info($"대기 중이던 광고 보상 지급 확인: {grant.Amount} ({grant.WatchId})");

            // 결제 서버는 서비스 초기화 전에 연결한다 (미지급 대기열은 초기화 때 디스크에서 읽는다).
            PlatformPurchase.Configure(SampleBackend.Purchases);
            var purchase = PlatformPurchase.Service;
            purchase.Granted += r => SampleLog.Info($"지난 실행의 구매 지급 확인: {r.ProductId} · 구매 확정 {(r.Confirmed ? "됨" : "안 됨")}");

            await InitializeAsync();

            // 계정 카테고리가 미지원이면 고정 사용자 ID를 쓴다. 로그인하지 않았으면 사용자 ID 없이 둔다.
            SampleBackend.ApplyPlayerId();
            if (PlatformServices.Player.PlayerId == null) SampleLog.Error("사용자 ID 없음: 계정 창에서 로그인하세요. 광고 보상과 결제 지급은 사용자 ID가 필요합니다.");

            // 지난 실행에서 지급 확인을 못 받은 보상을 다시 보낸다 (SPEC 5.3 초기화 5단계).
            if (rewards.Pending.Count > 0)
            {
                SampleLog.Info($"대기 중인 광고 보상 {rewards.Pending.Count}건 다시 요청");
                var granted = await rewards.ProcessPendingAsync();
                SampleLog.Info($"대기 보상 처리 완료: {granted}건 지급 확인");
            }

            // 끝나지 않은 구매를 복구한다 (디스크 대기열 + 스토어 미확정 거래).
            if (purchase.IsSupported)
            {
                var recovered = await purchase.RecoverAsync();
                if (recovered > 0) SampleLog.Info($"미지급 구매 복구: {recovered}건");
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

                if (categoryId == "auth")
                {
                    await manager.OpenAsync<AuthTestWindow>();
                    return;
                }

                if (categoryId == "cloudsave")
                {
                    await manager.OpenAsync<CloudSaveTestWindow>();
                    return;
                }

                if (categoryId == "achievements")
                {
                    await manager.OpenAsync<AchievementsTestWindow>();
                    return;
                }

                if (categoryId == "analytics")
                {
                    await manager.OpenAsync<AnalyticsTestWindow>();
                    return;
                }

                if (categoryId == "purchase")
                {
                    await manager.OpenAsync<PurchaseTestWindow>();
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
