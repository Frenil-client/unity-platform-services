using System;
using System.Collections.Generic;
using System.Globalization;
#if PS_SAMPLE_HAS_ACHIEVEMENTS
using Frenil.PlatformServices.Achievements;
#endif
#if PS_SAMPLE_HAS_CLOUDSAVE
using Frenil.PlatformServices.CloudSave;
#endif

namespace PlatformServicesSample
{
    /// <summary>
    /// 테스트 씬의 저장 데이터와 업적 정의. 저장 데이터는 형식 2("gems=N;stage=M")이고, 형식 1("gems:N")을 변환한다.
    /// </summary>
    public static class SampleSaveData
    {
        public const string Slot = "main";
        public const int FormatVersion = 2;

#if PS_SAMPLE_HAS_CLOUDSAVE
        public static SaveFormat CreateFormat() => new SaveFormat(FormatVersion).AddMigration(1, MigrateV1);
#endif

        /// <summary>형식 1 "gems:N" → 형식 2 "gems=N;stage=1".</summary>
        public static string MigrateV1(string v1)
        {
            if (v1 == null || !v1.StartsWith("gems:", StringComparison.Ordinal)) throw new FormatException("Not a v1 save: " + v1);
            return $"gems={int.Parse(v1.Substring(5), CultureInfo.InvariantCulture)};stage=1";
        }

        public static string Write(int gems, int stage) => $"gems={gems};stage={stage}";

        public static (int gems, int stage) Read(string payload)
        {
            var gems = 0;
            var stage = 1;
            if (string.IsNullOrEmpty(payload)) return (gems, stage);
            foreach (var part in payload.Split(';'))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 || !int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)) continue;
                if (kv[0] == "gems") gems = value;
                else if (kv[0] == "stage") stage = value;
            }

            return (gems, stage);
        }

        public const string FirstPurchase = "first_purchase";
        public const string WatchAds = "watch_ads";
        public const string StageMaster = "stage_master";

#if PS_SAMPLE_HAS_ACHIEVEMENTS
        /// <summary>first_purchase는 Steam 테스트 앱(480)의 업적 이름을 플랫폼 이름으로 쓴다.</summary>
        public static IReadOnlyList<AchievementDefinition> Achievements { get; } = new[]
        {
            new AchievementDefinition(FirstPurchase, 1, "ACH_WIN_ONE_GAME"),
            new AchievementDefinition(WatchAds, 5),
            new AchievementDefinition(StageMaster, 10),
        };
#endif
    }
}
