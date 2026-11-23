using System;
using System.Collections.Generic;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.CloudSave;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 게임의 진행 저장과 업적. 고른 캐릭터·코스튬·챕터를 저장 슬롯 "lobby"에 두고, 구매·광고·챕터 입장으로 업적을 준다.
    /// 저장과 업적은 사용자마다 따로다. 미지원 플랫폼(Android 업적)이면 조용히 건너뛴다.
    /// </summary>
    public static class GameProgress
    {
        public const string Slot = "lobby";
        public const string FirstPurchase = "first_purchase";
        public const string WatchAds = "watch_ads";
        public const string FirstChapter = "first_chapter";

        /// <summary>first_purchase는 Steam 테스트 앱(480)의 업적 이름을 플랫폼 이름으로 쓴다.</summary>
        public static readonly IReadOnlyList<AchievementDefinition> Achievements = new[]
        {
            new AchievementDefinition(FirstPurchase, 1, "ACH_WIN_ONE_GAME"),
            new AchievementDefinition(WatchAds, 3),
            new AchievementDefinition(FirstChapter),
        };

        private static readonly Dictionary<string, string> s_names = new()
        {
            { FirstPurchase, "첫 구매" },
            { WatchAds, "광고 3번 보기" },
            { FirstChapter, "첫 챕터 입장" },
        };

        private static bool s_saving;
        private static bool s_saveAgain;

        /// <summary>달성 안내. 로비 UI가 토스트로 보여 준다.</summary>
        public static event Action<string> AchievementUnlocked;

        /// <summary>서비스 초기화 전에 부른다.</summary>
        internal static void Configure()
        {
            PlatformCloudSave.Configure(new SaveFormat(1));
            PlatformAchievements.Configure(Achievements);
        }

        /// <summary>서비스가 다시 만들어질 때마다 건다.</summary>
        internal static void Bind(IAchievementService achievements)
        {
            achievements.Unlocked += state =>
            {
                var name = s_names.TryGetValue(state.Id, out var n) ? n : state.Id;
                LobbyLog.Info($"업적 달성: {state.Id}{(state.Pending ? " (플랫폼 반영 대기)" : string.Empty)}");
                AchievementUnlocked?.Invoke(name);
            };
        }

        // ------------------------------------------------------------ 저장

        /// <summary>로그인 뒤 지난 선택을 불러온다. 다른 기기 저장이 더 새로우면 그것을 쓴다.</summary>
        public static async Awaitable LoadAsync()
        {
            var save = PlatformCloudSave.Service;
            if (!save.IsSupported || save.State != ServiceState.Ready) return;

            var result = await save.LoadAsync(Slot);
            if (!result.IsSuccess)
            {
                LobbyLog.Warning($"진행 불러오기 실패: {result.Error}");
                return;
            }

            if (result.Value == null) return;
            var values = Parse(result.Value.Payload);
            if (values.TryGetValue("character", out var character)) LobbyServices.SelectedCharacterId = character;
            if (values.TryGetValue("costume", out var costume)) LobbyServices.SelectedCostumeId = costume;
            if (values.TryGetValue("chapter", out var chapter)) LobbyServices.SelectedChapterId = chapter;
            LobbyLog.Info($"진행 불러오기: {result.Value}");
        }

        /// <summary>지금 선택을 저장한다. 저장 중에 또 부르면 끝난 뒤 한 번 더 저장한다(마지막 선택이 남는다).</summary>
        public static void Save()
        {
            if (s_saving)
            {
                s_saveAgain = true;
                return;
            }

            _ = SaveLoopAsync();
        }

        private static async Awaitable SaveLoopAsync()
        {
            var save = PlatformCloudSave.Service;
            if (!save.IsSupported || save.State != ServiceState.Ready) return;

            s_saving = true;
            try
            {
                do
                {
                    s_saveAgain = false;
                    var payload = Write(LobbyServices.SelectedCharacterId, LobbyServices.SelectedCostumeId, LobbyServices.SelectedChapterId);
                    var result = await save.SaveAsync(Slot, payload);
                    if (result.IsSuccess) continue;

                    LobbyLog.Warning($"진행 저장 실패: {result.Error}");
                    // 다른 기기가 더 새로 저장했다. 그쪽을 받은 뒤 지금 선택으로 다시 저장한다.
                    if (result.Error.SdkCode == "SAVE_CONFLICT")
                    {
                        var mine = payload;
                        await save.LoadAsync(Slot);
                        await save.SaveAsync(Slot, mine);
                    }
                }
                while (s_saveAgain);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                s_saving = false;
            }
        }

        private static string Write(string character, string costume, string chapter)
        {
            var builder = new StringBuilder();
            Append(builder, "character", character);
            Append(builder, "costume", costume);
            Append(builder, "chapter", chapter);
            return builder.ToString();
        }

        private static void Append(StringBuilder builder, string key, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (builder.Length > 0) builder.Append(';');
            builder.Append(key).Append('=').Append(value);
        }

        private static Dictionary<string, string> Parse(string payload)
        {
            var values = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(payload)) return values;
            foreach (var part in payload.Split(';'))
            {
                var index = part.IndexOf('=');
                if (index > 0) values[part.Substring(0, index)] = part.Substring(index + 1);
            }

            return values;
        }

        // ------------------------------------------------------------ 업적

        public static void Unlock(string id) => Record(s => s.UnlockAsync(id));

        public static void Increment(string id) => Record(s => s.IncrementAsync(id));

        private static void Record(Func<IAchievementService, Awaitable<Result<AchievementState>>> call)
        {
            var achievements = PlatformAchievements.Service;
            if (!achievements.IsSupported || achievements.State != ServiceState.Ready) return;
            _ = RecordAsync(call, achievements);
        }

        private static async Awaitable RecordAsync(Func<IAchievementService, Awaitable<Result<AchievementState>>> call, IAchievementService achievements)
        {
            try
            {
                var result = await call(achievements);
                if (!result.IsSuccess) LobbyLog.Warning($"업적 기록 실패: {result.Error}");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }
    }
}
