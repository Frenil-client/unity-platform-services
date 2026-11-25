using System;
using Frenil.PlatformServices;
#if PS_SAMPLE_HAS_ADS
using Frenil.PlatformServices.Ads;
#endif
#if PS_SAMPLE_HAS_ANALYTICS
using Frenil.PlatformServices.Analytics;
#endif
#if PS_SAMPLE_HAS_AUTH
using Frenil.PlatformServices.Auth;
#endif
#if PS_SAMPLE_HAS_CLOUDSAVE
using Frenil.PlatformServices.CloudSave;
#endif
#if PS_SAMPLE_HAS_PURCHASE
using Frenil.PlatformServices.Purchase;
#endif
#if PS_SAMPLE_HAS_CONTENT
using Frenil.PlatformServices.Content;
using Frenil.PlatformServices.Content.Fake;
#endif
using System.Collections.Generic;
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
    /// 카테고리 패키지가 없으면 그 버튼을 끄고 적용이 필요하다고 알린다. 패키지를 설치하면 다시 컴파일되어 버튼이 켜진다.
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

        [Tooltip("프로젝트 설정 에셋(Resources/PlatformServicesConfig)에 현재 빌드 대상 프로필이 없을 때 쓸 프로필. 샘플의 PlatformServicesTest 프로필(fake 제공사).")]
        [SerializeField] private PlatformServicesProfile _fallbackProfile;

        private float _nextRefresh;
        private bool _initializing;

        private void Awake()
        {
            if (_fallbackProfile != null) PlatformServicesConfig.FallbackProfile = _fallbackProfile;
            EnsureEventSystem();

            _initializeButton.onClick.AddListener(() => _ = InitializeAsync());

            foreach (var row in _categories)
            {
                var categoryId = row.CategoryId;
                row.Button.onClick.AddListener(() => _ = OpenCategoryAsync(categoryId));
                row.Button.interactable = SampleCategories.IsInstalled(categoryId);
            }
        }

        private async void Start()
        {
            var profile = PlatformServicesConfig.LoadActiveProfile();
            _header.text = profile == null
                ? "플랫폼 기능 테스트 · <color=#ffb74d>현재 빌드 대상의 프로필 없음</color>"
                : $"플랫폼 기능 테스트 · 프로필 {profile.name}{(profile == _fallbackProfile ? " (샘플 기본)" : string.Empty)}";

            ReportMissingCategories();

#if PS_SAMPLE_HAS_ANALYTICS
            // 분석: 이벤트 정의와 수집 동의 저장소. 동의는 분석 창에서 바꾼다(묻기 전이면 이벤트를 버린다).
            PlatformAnalytics.Configure(SampleAnalytics.CreateSchema(), SampleBackend.AnalyticsConsent);
#endif

#if PS_SAMPLE_HAS_CLOUDSAVE
            // 저장: 게임 데이터 형식(2, 형식 1 변환). 사용자별 기기 사본을 쓴다.
            PlatformCloudSave.Configure(SampleSaveData.CreateFormat(), SampleBackend.SaveSlots);
#endif

            // 업적: 정의 목록과 사용자별 기기 기록.
            SampleBackend.ConfigureAchievements();

            // 계정: 서비스 초기화 때 자동 로그인하고, 로그인 결과(게임 사용자 ID)를 PlatformServices.Player에 넣는다.
            SampleBackend.ConfigureAuth();
#if PS_SAMPLE_HAS_AUTH
            PlatformAuth.Service.UserChanged += user => SampleLog.Info(user == null ? "로그아웃됨" : $"로그인 사용자: {user}");
#endif
#if PS_SAMPLE_HAS_ADS
            var rewards = PlatformAds.ConfigureRewards(SampleBackend.AdRewards);
            rewards.Granted += grant => SampleLog.Info($"대기 중이던 광고 보상 지급 확인: {grant.Amount} ({grant.WatchId})");
#endif

#if PS_SAMPLE_HAS_PURCHASE
            // 결제 서버는 서비스 초기화 전에 연결한다 (미지급 대기열은 초기화 때 디스크에서 읽는다).
            PlatformPurchase.Configure(SampleBackend.Purchases);
            var purchase = PlatformPurchase.Service;
            purchase.Granted += r => SampleLog.Info($"지난 실행의 구매 지급 확인: {r.ProductId} · 구매 확정 {(r.Confirmed ? "됨" : "안 됨")}");
#endif

#if PS_SAMPLE_HAS_CONTENT
            // 리소스: 시작 라벨(게임이 이미 정했으면 그대로)과 fake 제공사가 돌려줄 샘플 리소스.
            if (string.IsNullOrEmpty(PlatformContent.BootLabel)) PlatformContent.Configure(ContentEdgeCaseScenarios.SampleBootLabel);
            FakeContent.Register(ContentEdgeCaseScenarios.SampleAddress, new TextAsset("안녕하세요, 리소스 카테고리") { name = "greeting" });
            // 서비스를 처음 꺼내면 프로필로 모든 카테고리를 만든다. 다른 카테고리 Configure 뒤에 둔다.
            PlatformContent.Service.Downloaded += label => SampleLog.Info($"리소스 받기 끝(Downloaded 알림): {label}");
#endif

            await InitializeAsync();

            // 계정 카테고리가 미지원이면 고정 사용자 ID를 쓴다. 로그인하지 않았으면 사용자 ID 없이 둔다.
            SampleBackend.ApplyPlayerId();
            if (PlatformServices.Player.PlayerId == null && SampleCategories.IsInstalled("auth")) SampleLog.Error("사용자 ID 없음: 계정 창에서 로그인하세요. 광고 보상과 결제 지급은 사용자 ID가 필요합니다.");

            // 지난 실행의 광고 보상과 구매는 로그인과 초기화 안에서 패키지가 스스로 다시 보낸다 (SPEC 5.3 초기화 5단계).
            // 결과는 위에서 건 Granted 알림으로 로그에 남는다. 게임 코드가 ProcessPendingAsync, RecoverAsync를 부르지 않는다.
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
            if (!SampleCategories.IsInstalled(categoryId))
            {
                SampleLog.Error($"{SampleCategories.NameOf(categoryId)} 카테고리가 적용되지 않았습니다. Window ▸ Frenil ▸ Platform Services에서 설치하세요.");
                return;
            }

            var manager = UIManager.Instance;
            if (manager == null)
            {
                SampleLog.Error("UIManager가 없습니다. Resources/UIBootstrap 설정을 확인하세요.");
                return;
            }

            try
            {
#if PS_SAMPLE_HAS_ADS
                if (categoryId == "ads")
                {
                    await manager.OpenAsync<AdsTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_AUTH
                if (categoryId == "auth")
                {
                    await manager.OpenAsync<AuthTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_CLOUDSAVE
                if (categoryId == "cloudsave")
                {
                    await manager.OpenAsync<CloudSaveTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_ACHIEVEMENTS
                if (categoryId == "achievements")
                {
                    await manager.OpenAsync<AchievementsTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_ANALYTICS
                if (categoryId == "analytics")
                {
                    await manager.OpenAsync<AnalyticsTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_CONTENT
                if (categoryId == "content")
                {
                    await manager.OpenAsync<ContentTestWindow>();
                    return;
                }
#endif

#if PS_SAMPLE_HAS_PURCHASE
                if (categoryId == "purchase")
                {
                    await manager.OpenAsync<PurchaseTestWindow>();
                    return;
                }
#endif

                var popup = await manager.OpenAsync<CategoryInfoPopup>();
                if (popup != null) popup.Show(categoryId);
            }
            catch (Exception e)
            {
                SampleLog.Error($"{SampleCategories.NameOf(categoryId)} 창 열기 실패: {e.Message}");
                Debug.LogException(e);
            }
        }

        /// <summary>설치되지 않은 카테고리를 실행 기록에 알린다. 버튼은 Awake에서 꺼 두었다.</summary>
        private static void ReportMissingCategories()
        {
            var missing = new List<string>();
            foreach (var (id, name) in SampleCategories.All)
            {
                if (!SampleCategories.IsInstalled(id)) missing.Add($"{name}({SampleCategories.PackageOf(id)})");
            }

            if (missing.Count == 0) return;
            SampleLog.Notice($"카테고리 적용 필요: {string.Join(", ", missing)}. Window ▸ Frenil ▸ Platform Services에서 설치하면 다시 컴파일되어 버튼이 켜집니다.");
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
