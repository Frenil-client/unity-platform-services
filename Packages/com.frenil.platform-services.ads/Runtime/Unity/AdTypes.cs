using System.Collections.Generic;

namespace Frenil.PlatformServices.Ads
{
    public static class AdsCategory
    {
        public static readonly string Id = "ads";
    }

    public enum AdShowOutcome
    {
        /// <summary>끝까지 시청. 서버에 보상을 요청한다.</summary>
        Completed = 0,

        /// <summary>중간에 닫음. 보상 없음, 안내 없음, 다음 제공사로 넘기지 않는다.</summary>
        Closed,
    }

    /// <summary>제공사 하나가 돌려주는 표시 결과.</summary>
    public readonly struct AdProviderShowResult
    {
        public AdProviderShowResult(AdShowOutcome outcome, string sdkToken)
        {
            Outcome = outcome;
            SdkToken = sdkToken;
        }

        public AdShowOutcome Outcome { get; }

        /// <summary>SDK가 준 시청 고유 값. 없으면 제공사가 만들어 넣는다.</summary>
        public string SdkToken { get; }
    }

    /// <summary>게임 코드가 받는 표시 결과.</summary>
    public sealed class AdShowResult
    {
        public AdShowResult(string placement, string providerId, AdShowOutcome outcome, string watchId, IReadOnlyList<string> triedProviders)
        {
            Placement = placement;
            ProviderId = providerId;
            Outcome = outcome;
            WatchId = watchId;
            TriedProviders = triedProviders;
        }

        public string Placement { get; }

        /// <summary>실제로 광고를 표시한 제공사.</summary>
        public string ProviderId { get; }

        public AdShowOutcome Outcome { get; }

        /// <summary>제공사 ID + SDK 시청 값. 보상 지급 요청의 중복 방지 키.</summary>
        public string WatchId { get; }

        /// <summary>이번 요청에서 시도한 제공사 (표시한 제공사 포함, 시도 순서).</summary>
        public IReadOnlyList<string> TriedProviders { get; }
    }
}
