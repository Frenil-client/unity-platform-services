using UnityEngine;

namespace Frenil.PlatformServices.Ads.Fake
{
    /// <summary>가짜 광고 제공사의 시나리오. 설정 에셋이 없으면 모든 동작이 성공한다.</summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Ads/Fake Ad Settings", fileName = "FakeAdSettings")]
    public sealed class FakeAdSettings : ProviderSettings
    {
        [SerializeField] private bool failInitialize;
        [SerializeField] private bool failLoad;
        [SerializeField] private bool failShow;
        [SerializeField] private AdShowOutcome showOutcome = AdShowOutcome.Completed;

        [Tooltip("불러오기에 걸리는 시간(초). 0이면 즉시 준비된다.")]
        [Min(0f)]
        [SerializeField] private float loadDelaySeconds;

        public bool FailInitialize => failInitialize;

        public bool FailLoad => failLoad;

        public bool FailShow => failShow;

        public AdShowOutcome ShowOutcome => showOutcome;

        public float LoadDelaySeconds => loadDelaySeconds;
    }
}
