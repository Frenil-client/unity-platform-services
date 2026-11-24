// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_ADS
using System.Collections.Generic;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>
    /// 실제 SDK 교차 검증. 실제 SDK 제공사(AdMob, Yandex)의 광고 단위 ID를 실행 중에만 존재하지 않는 값으로 바꿔
    /// 실제 SDK가 진짜 불러오기 오류를 돌려주게 하고, 서비스가 다른 제공사로 대체하는지 본다.
    /// 우선순위는 프로필 에셋을 바꾸지 않고 실행 중 복제본으로 뒤집는다.
    /// fake 시나리오와 달리 실패를 만드는 쪽이 실제 SDK다. 다만 표시 단계 실패는 실제 SDK로 만들 수 없어 fake로만 본다.
    /// </summary>
    public static class RealSdkCrossCheck
    {
        /// <summary>현재 서비스가 쓰는 프로필의 광고 제공사 항목 (우선순위 순서).</summary>
        public static IReadOnlyList<ProviderEntry> Entries()
        {
            var profile = PlatformServices.ActiveProfile;
            return profile == null ? new List<ProviderEntry>() : profile.GetProviders(AdsCategory.Id);
        }

        public static bool IsFailing(ProviderEntry entry)
        {
            return entry?.Settings is IAdUnitDebugOverride o && !string.IsNullOrEmpty(o.DebugAdUnitOverride);
        }

        public static bool CanFail(ProviderEntry entry) => entry?.Settings is IAdUnitDebugOverride;

        /// <summary>rank번째(0부터) 제공사의 실패를 켜고 끈 뒤 서비스를 다시 만든다. 돌려주는 값은 안내 문장.</summary>
        public static async Awaitable<string> ToggleFailAsync(int rank)
        {
            var entries = Entries();
            if (rank >= entries.Count) return $"{rank + 1}순위 광고 제공사가 없습니다.";

            var entry = entries[rank];
            if (!(entry.Settings is IAdUnitDebugOverride target))
            {
                return $"'{entry.ProviderId}'는 실제 SDK 제공사가 아니라 이 방법으로 실패시킬 수 없습니다. fake 시나리오를 쓰세요.";
            }

            var failing = string.IsNullOrEmpty(target.DebugAdUnitOverride);
            target.DebugAdUnitOverride = failing ? AdUnitDebugOverride.InvalidAdUnitId : null;

            // 이미 불러온 광고가 남지 않게 서비스를 다시 만든다. 덮어쓰기는 설정 에셋 인스턴스에 있어 유지된다.
            PlatformServices.Build(PlatformServices.ActiveProfile);
            await PlatformServices.InitializeAsync();

            return failing
                ? $"{rank + 1}순위 '{entry.ProviderId}'의 광고 단위를 존재하지 않는 값으로 바꿨습니다. 불러오기를 누르면 실제 SDK 오류가 나야 합니다."
                : $"{rank + 1}순위 '{entry.ProviderId}'를 원래 광고 단위로 되돌렸습니다.";
        }

        /// <summary>1순위와 2순위를 바꾼 복제 프로필로 서비스를 다시 만든다.</summary>
        public static async Awaitable<string> SwapFirstTwoAsync()
        {
            var source = PlatformServices.ActiveProfile;
            if (source == null) return "프로필이 없습니다.";

            var entries = new List<ProviderEntry>(source.GetProviders(AdsCategory.Id));
            if (entries.Count < 2) return "광고 제공사가 둘 이상이어야 순서를 바꿀 수 있습니다.";

            (entries[0], entries[1]) = (entries[1], entries[0]);
            var swapped = Object.Instantiate(source);
            swapped.name = source.name.Replace(" (순서 바꿈)", string.Empty) + " (순서 바꿈)";
            swapped.SetProviders(AdsCategory.Id, entries);

            PlatformServices.Build(swapped);
            await PlatformServices.InitializeAsync();
            return $"우선순위: {entries[0].ProviderId} > {entries[1].ProviderId} (프로필 에셋은 그대로)";
        }

        /// <summary>모든 실패 덮어쓰기를 끈다. 시나리오 적용과 앱 재시작 흉내 때 부른다.</summary>
        public static void ClearAll()
        {
            foreach (var entry in Entries())
            {
                if (entry?.Settings is IAdUnitDebugOverride target) target.DebugAdUnitOverride = null;
            }
        }

        /// <summary>제공사별 상태 여러 줄. 예: "1. yandex  준비됨", "2. admob  초기화 실패".</summary>
        public static string Describe(IAdService ads, string placement)
        {
            var builder = new StringBuilder();
            var entries = Entries();
            var statuses = ads.GetProviderStatuses(placement);
            for (var i = 0; i < statuses.Count; i++)
            {
                var status = statuses[i];
                ProviderEntry entry = null;
                foreach (var e in entries)
                {
                    if (e != null && e.ProviderId == status.ProviderId) entry = e;
                }

                string state;
                if (!status.Initialized) state = "<color=#9e9e9e>빠짐 (초기화 실패 또는 미지원)</color>";
                else if (!status.HasPlacement) state = "<color=#9e9e9e>이 광고 위치 없음</color>";
                else if (status.Ready) state = "<color=#81c784>준비됨</color>";
                else state = "준비 안 됨";

                var failing = IsFailing(entry) ? "  <color=#ff8a80>[실패시킴]</color>" : string.Empty;
                if (i > 0) builder.Append('\n');
                builder.Append(i + 1).Append(". ").Append(status.ProviderId).Append("  ").Append(state).Append(failing);
            }

            return builder.Length == 0 ? "제공사 없음" : builder.ToString();
        }
    }
}
#endif
