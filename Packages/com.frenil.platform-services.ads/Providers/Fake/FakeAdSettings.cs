using UnityEngine;

namespace Frenil.PlatformServices.Ads.Fake
{
    /// <summary>가짜 광고 제공사의 시나리오. 설정 에셋이 없으면 모든 동작이 성공한다.</summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Ads/Fake Ad Settings", fileName = "FakeAdSettings")]
    public sealed class FakeAdSettings : ProviderSettings
    {
        [Header("초기화, 불러오기")]
        [SerializeField] private bool failInitialize;
        [SerializeField] private bool failLoad;

        [Tooltip("불러오기 콜백이 끝내 오지 않는다. 서비스의 불러오기 시간 제한을 시험한다.")]
        [SerializeField] private bool loadNeverCompletes;

        [Tooltip("불러오기에 걸리는 시간(초). 0이면 즉시 준비된다.")]
        [Min(0f)]
        [SerializeField] private float loadDelaySeconds;

        [Header("표시")]
        [SerializeField] private bool failShow;
        [SerializeField] private AdShowOutcome showOutcome = AdShowOutcome.Completed;

        [Tooltip("광고가 화면에 떠 있는 시간(초). 0이면 즉시 닫힌다.")]
        [Min(0f)]
        [SerializeField] private float showDurationSeconds;

        [Tooltip("음수면 닫히기 전에 보상 콜백. 0 이상이면 닫힌 뒤 이만큼(초) 늦게 보상 콜백이 온다.")]
        [SerializeField] private float rewardAfterCloseSeconds = -1f;

        [Tooltip("닫힘 콜백이 끝내 오지 않는다.")]
        [SerializeField] private bool closeNeverArrives;

        [Tooltip("SDK 콜백을 메인 스레드가 아닌 스레드에서 보낸다.")]
        [SerializeField] private bool callbacksFromBackgroundThread;

        [Tooltip("비우면 표시마다 새 SDK 값. 값을 넣으면 매번 같은 SDK 값을 돌려준다 (에디터 대체 광고처럼).")]
        [SerializeField] private string fixedSdkToken;

        public bool FailInitialize => failInitialize;

        public bool FailLoad => failLoad;

        public bool LoadNeverCompletes => loadNeverCompletes;

        public float LoadDelaySeconds => loadDelaySeconds;

        public bool FailShow => failShow;

        public AdShowOutcome ShowOutcome => showOutcome;

        public float ShowDurationSeconds => showDurationSeconds;

        public float RewardAfterCloseSeconds => rewardAfterCloseSeconds;

        public bool CloseNeverArrives => closeNeverArrives;

        public bool CallbacksFromBackgroundThread => callbacksFromBackgroundThread;

        public string FixedSdkToken => fixedSdkToken;
    }
}
