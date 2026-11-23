using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.CloudSave.Fake;
using LobbyFlow.UI;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 게임의 진행 저장과 업적. 고른 캐릭터·코스튬·챕터, 살펴본 캐릭터, 들어간 챕터를 저장 슬롯 "lobby"에 두고,
    /// 구매·광고·챕터·캐릭터·코스튬·클리어로 업적을 준다. 저장과 업적은 사용자마다 따로다.
    /// 미지원 플랫폼(Android 업적)이면 조용히 건너뛴다.
    /// </summary>
    public static class GameProgress
    {
        public const string Slot = "lobby";

        public const string FirstPurchase = "first_purchase";
        public const string WatchAds = "watch_ads";
        public const string FirstChapter = "first_chapter";
        public const string VisitChapters = "visit_chapters";
        public const string ViewCharacters = "view_characters";
        public const string ChangeCostume = "change_costume";
        public const string FirstClear = "first_clear";

        /// <summary>first_purchase는 Steam 테스트 앱(480)의 업적 이름을 플랫폼 이름으로 쓴다.</summary>
        public static readonly IReadOnlyList<AchievementDefinition> Achievements = new[]
        {
            new AchievementDefinition(FirstPurchase, 1, "ACH_WIN_ONE_GAME"),
            new AchievementDefinition(WatchAds, 3),
            new AchievementDefinition(FirstChapter),
            new AchievementDefinition(VisitChapters, 3),
            new AchievementDefinition(ViewCharacters, 3),
            new AchievementDefinition(ChangeCostume),
            new AchievementDefinition(FirstClear),
        };

        private static readonly Dictionary<string, (string Name, string Hint)> s_text = new()
        {
            { FirstPurchase, ("첫 구매", "상점에서 아무 상품이나 구매") },
            { WatchAds, ("광고 3번 보기", "광고 보상을 3번 받기") },
            { FirstChapter, ("첫 챕터 입장", "챕터에 들어가기") },
            { VisitChapters, ("모든 챕터 방문", "서로 다른 챕터 3곳에 들어가기") },
            { ViewCharacters, ("캐릭터 살펴보기", "캐릭터 3명의 상세 정보 보기") },
            { ChangeCostume, ("새 옷", "코스튬을 입혀 출전 캐릭터로 고르기") },
            { FirstClear, ("첫 클리어", "던전에서 클리어 누르기") },
        };

        private static readonly HashSet<string> s_viewed = new();
        private static readonly HashSet<string> s_visited = new();
        private static bool s_saving;
        private static bool s_saveAgain;
        private static IAchievementService s_achievements;

        /// <summary>달성 안내. 로비 UI가 토스트로 보여 준다. 인자는 업적 이름.</summary>
        public static event Action<string> AchievementUnlocked;

        /// <summary>진행을 불러왔다(로그인, 계정 전환, 다른 기기 저장 받음). 로비가 선택 표시를 다시 그린다.</summary>
        public static event Action Loaded;

        /// <summary>마지막 저장 결과(설정 창).</summary>
        public static string LastSaveStatus { get; private set; } = "아직 저장하지 않음";

        public static string NameOf(string id) => s_text.TryGetValue(id, out var text) ? text.Name : id;

        public static string HintOf(string id) => s_text.TryGetValue(id, out var text) ? text.Hint : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_viewed.Clear();
            s_visited.Clear();
            s_saving = false;
            s_saveAgain = false;
            s_achievements = null;
            LastSaveStatus = "아직 저장하지 않음";
        }

        /// <summary>서비스 초기화 전에 부른다.</summary>
        internal static void Configure()
        {
            PlatformCloudSave.Configure(new SaveFormat(1));
            PlatformAchievements.Configure(Achievements);
        }

        /// <summary>서비스가 다시 만들어질 때마다 건다.</summary>
        internal static void Bind(IAchievementService achievements)
        {
            if (s_achievements != null) s_achievements.Unlocked -= OnUnlocked;
            s_achievements = achievements;
            s_achievements.Unlocked += OnUnlocked;

            // 같은 저장 버전에 내용이 다르면(두 기기가 동시에 저장) 유저에게 묻는다.
            PlatformCloudSave.Service.ConflictHandler = AskConflictAsync;
        }

        private static void OnUnlocked(AchievementState state)
        {
            LobbyLog.Info($"업적 달성: {state.Id}{(state.Pending ? " (플랫폼 반영 대기)" : string.Empty)}");
            AchievementUnlocked?.Invoke(NameOf(state.Id));
        }

        private static async Awaitable<ConflictChoice> AskConflictAsync(SaveConflict conflict)
        {
            var useCloud = await ErrorPopup.AskRetryAsync(
                $"이 기기와 다른 기기의 진행이 서로 다릅니다.\n이 기기: {conflict.Local.SavedAtUtc.ToLocalTime():MM-dd HH:mm} 저장\n다른 기기: {conflict.Cloud.SavedAtUtc.ToLocalTime():MM-dd HH:mm} 저장",
                default, "이 기기 유지", "다른 기기 불러오기", "진행 선택");
            LobbyLog.Info($"저장 충돌: {(useCloud ? "다른 기기" : "이 기기")} 선택");
            return useCloud ? ConflictChoice.UseCloud : ConflictChoice.KeepLocal;
        }

        // ------------------------------------------------------------ 저장

        /// <summary>로그인 뒤 그 사용자의 진행을 불러온다. 다른 기기 저장이 더 새로우면 그것을 쓴다. 저장이 없으면 처음 상태.</summary>
        public static async Awaitable LoadAsync()
        {
            var save = PlatformCloudSave.Service;
            if (!save.IsSupported || save.State != ServiceState.Ready) return;

            var result = await save.LoadAsync(Slot);
            if (!result.IsSuccess)
            {
                LobbyLog.Warning($"진행 불러오기 실패: {result.Error}");
                MessageToast.Show("저장된 진행을 불러오지 못했습니다.");
                return;
            }

            var values = Parse(result.Value?.Payload);
            LobbyServices.SelectedCharacterId = values.TryGetValue("character", out var character) ? character : null;
            LobbyServices.SelectedCostumeId = values.TryGetValue("costume", out var costume) ? costume : null;
            LobbyServices.SelectedChapterId = values.TryGetValue("chapter", out var chapter) ? chapter : null;
            ReadSet(values, "viewed", s_viewed);
            ReadSet(values, "visited", s_visited);

            if (result.Value == null)
            {
                LobbyLog.Info("진행 불러오기: 저장 없음(처음 시작)");
            }
            else
            {
                LobbyLog.Info($"진행 불러오기: {result.Value}");
                var otherDevice = result.Value.Source == SaveSource.Cloud && result.Value.DeviceId != CloudSaveDevice.GetOrCreate();
                if (otherDevice) MessageToast.Show($"다른 기기에서 {result.Value.SavedAtUtc.ToLocalTime():MM-dd HH:mm}에 저장한 진행을 불러왔습니다.");
                LastSaveStatus = $"{result.Value.SavedAtUtc.ToLocalTime():HH:mm:ss} 저장분 불러옴 · 버전 {result.Value.Revision}";
            }

            Loaded?.Invoke();
        }

        /// <summary>지금 진행을 저장한다. 저장 중에 또 부르면 끝난 뒤 한 번 더 저장한다(마지막 상태가 남는다).</summary>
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
                    var payload = Write();
                    var result = await save.SaveAsync(Slot, payload);
                    if (result.IsSuccess)
                    {
                        LastSaveStatus = $"{DateTime.Now:HH:mm:ss} 저장 · 버전 {result.Value.Revision} · " +
                                         (!save.IsCloud ? "기기에만 저장(클라우드 없음)" : result.Value.Uploaded ? "클라우드 반영됨" : "클라우드 업로드 대기");
                        continue;
                    }

                    LobbyLog.Warning($"진행 저장 실패: {result.Error}");
                    LastSaveStatus = $"{DateTime.Now:HH:mm:ss} 저장 실패 · {result.Error.SdkCode ?? result.Error.Kind.ToString()}";

                    // 다른 기기가 더 새로 저장했다. 그쪽을 받은 뒤 지금 상태로 다시 저장한다.
                    if (result.Error.SdkCode == "SAVE_CONFLICT")
                    {
                        var mine = payload;
                        await save.LoadAsync(Slot);
                        var again = await save.SaveAsync(Slot, mine);
                        if (again.IsSuccess) LastSaveStatus = $"{DateTime.Now:HH:mm:ss} 다른 기기 저장을 받은 뒤 다시 저장 · 버전 {again.Value.Revision}";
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

        /// <summary>올리지 못한 저장과 반영 못 한 업적을 다시 보낸다(설정 창의 지금 동기화).</summary>
        public static async Awaitable<string> SyncAsync()
        {
            var save = PlatformCloudSave.Service;
            var uploaded = save.IsSupported && save.State == ServiceState.Ready ? await save.SyncAsync() : 0;
            var achievements = PlatformAchievements.Service;
            var synced = achievements.IsSupported && achievements.State == ServiceState.Ready ? await achievements.SyncAsync() : 0;
            return $"저장 {uploaded}건 올림 · 업적 {synced}건 반영";
        }

        /// <summary>
        /// 다른 기기가 이 사용자의 진행을 저장한 것처럼 클라우드만 바꾸고 다시 불러온다(개발자 메뉴, 가짜 클라우드에서만).
        /// sameRevision이면 같은 저장 버전에 다른 내용(충돌 질문)을 만든다.
        /// </summary>
        public static async Awaitable<string> SimulateOtherDeviceAsync(bool sameRevision)
        {
            var playerId = PlatformServices.Player.PlayerId;
            var save = PlatformCloudSave.Service;
            if (playerId == null || !save.IsCloud || !save.ActiveProviders.Contains("fake")) return "가짜 클라우드(fake)에서만 할 수 있습니다.";

            // 다른 기기에서는 다른 챕터를 골라 두었다.
            var chapter = LobbyServices.SelectedChapterId == "chapter02" ? "chapter03" : "chapter02";
            var payload = Write(chapter);
            FakeCloud.WriteFromOtherDevice(playerId, playerId, Slot, payload, sameRevision ? 0 : 1);
            await LoadAsync();
            return sameRevision ? "같은 버전 충돌을 만들고 다시 불러왔습니다." : $"다른 기기가 '{chapter}'를 골라 저장했습니다.";
        }

        private static string Write(string chapterOverride = null)
        {
            var builder = new StringBuilder();
            Append(builder, "character", LobbyServices.SelectedCharacterId);
            Append(builder, "costume", LobbyServices.SelectedCostumeId);
            Append(builder, "chapter", chapterOverride ?? LobbyServices.SelectedChapterId);
            Append(builder, "viewed", string.Join(",", s_viewed));
            Append(builder, "visited", string.Join(",", s_visited));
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

        private static void ReadSet(Dictionary<string, string> values, string key, HashSet<string> set)
        {
            set.Clear();
            if (!values.TryGetValue(key, out var text)) return;
            foreach (var item in text.Split(','))
            {
                if (item.Length > 0) set.Add(item);
            }
        }

        // ------------------------------------------------------------ 게임 행동

        /// <summary>캐릭터 상세를 열어 봤다. 처음 본 캐릭터면 업적 진행과 저장.</summary>
        public static void CharacterViewed(string characterId)
        {
            if (string.IsNullOrEmpty(characterId) || !s_viewed.Add(characterId)) return;
            Report(ViewCharacters, s_viewed.Count);
            Save();
        }

        /// <summary>챕터에 들어갔다. 처음 들어간 챕터면 업적 진행과 저장.</summary>
        public static void ChapterVisited(string chapterId)
        {
            Unlock(FirstChapter);
            if (string.IsNullOrEmpty(chapterId) || !s_visited.Add(chapterId)) return;
            Report(VisitChapters, s_visited.Count);
            Save();
        }

        /// <summary>출전 선택을 저장한다. 코스튬을 입혔으면 업적.</summary>
        public static void SelectionChanged()
        {
            if (!string.IsNullOrEmpty(LobbyServices.SelectedCostumeId)) Unlock(ChangeCostume);
            Save();
        }

        // ------------------------------------------------------------ 업적

        public static IReadOnlyList<AchievementState> AllAchievements
        {
            get
            {
                var achievements = PlatformAchievements.Service;
                return achievements.IsSupported ? achievements.All : Array.Empty<AchievementState>();
            }
        }

        public static void Unlock(string id) => Record(s => s.UnlockAsync(id));

        public static void Increment(string id) => Record(s => s.IncrementAsync(id));

        private static void Report(string id, int progress) => Record(s => s.ReportProgressAsync(id, progress));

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
