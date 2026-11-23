using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices.Analytics
{
    public static class AnalyticsCategory
    {
        public static readonly string Id = "analytics";
    }

    public enum TrackOutcome
    {
        /// <summary>제공사가 받았다.</summary>
        Sent = 0,

        /// <summary>그 제공사의 매핑에 없는 이벤트라 보내지 않았다.</summary>
        SkippedNoMapping,

        /// <summary>제공사가 실패했다. 다른 제공사 전송은 계속했다.</summary>
        Failed,
    }

    public readonly struct ProviderTrackResult
    {
        public ProviderTrackResult(string providerId, TrackOutcome outcome, string providerEventName, ServiceError error)
        {
            ProviderId = providerId;
            Outcome = outcome;
            ProviderEventName = providerEventName;
            Error = error;
        }

        public string ProviderId { get; }

        public TrackOutcome Outcome { get; }

        /// <summary>제공사로 보낸 이름(매핑 뒤). 보내지 않았으면 null.</summary>
        public string ProviderEventName { get; }

        public ServiceError Error { get; }

        public override string ToString() => Error == null ? $"{ProviderId}: {Outcome} {ProviderEventName}" : $"{ProviderId}: {Outcome} ({Error})";
    }

    /// <summary>Track 한 번의 결과. 동의 전이면 Dropped, 스키마에 맞지 않으면 Rejected.</summary>
    public sealed class TrackReport
    {
        public TrackReport(string eventName, bool dropped, IReadOnlyList<SchemaIssue> issues, IReadOnlyList<ProviderTrackResult> providers)
        {
            EventName = eventName;
            Dropped = dropped;
            Issues = issues ?? Array.Empty<SchemaIssue>();
            Providers = providers ?? Array.Empty<ProviderTrackResult>();
        }

        public string EventName { get; }

        /// <summary>수집 동의가 없어 버렸다.</summary>
        public bool Dropped { get; }

        public IReadOnlyList<SchemaIssue> Issues { get; }

        /// <summary>스키마 문제로 어떤 제공사에도 보내지 않았다.</summary>
        public bool Rejected => Issues.Count > 0;

        public IReadOnlyList<ProviderTrackResult> Providers { get; }

        public int SentCount
        {
            get
            {
                var n = 0;
                foreach (var p in Providers)
                {
                    if (p.Outcome == TrackOutcome.Sent) n++;
                }

                return n;
            }
        }

        public override string ToString()
        {
            if (Dropped) return $"{EventName}: dropped (no consent)";
            if (Rejected) return $"{EventName}: rejected ({string.Join(", ", Issues)})";
            return $"{EventName}: {string.Join(", ", Providers)}";
        }
    }
}
