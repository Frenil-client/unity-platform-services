using System;
using System.Collections.Generic;
using System.IO;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.CloudSave.Fake;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>저장 시나리오를 적용할 때 넘기는 값. 서비스는 이미 초기화돼 있다(로그인 뒤).</summary>
    public sealed class CloudSaveScenarioContext
    {
        public FakeCloudSaveProvider Cloud;
        public string PlayerKey;
        public string PlayerId;
    }

    /// <summary>저장 엣지케이스 하나. 적용하면 서비스를 다시 만들고(앱 재시작) 가짜 클라우드와 기기 사본을 상황에 맞게 바꾼다.</summary>
    public sealed class CloudSaveEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;

        /// <summary>초기화 전에 가짜 클라우드를 설정한다.</summary>
        public Action<FakeCloudSaveProvider> BeforeInit;

        /// <summary>초기화 뒤 저장 파일과 클라우드를 바꾼다(다른 기기 저장, 파일 깨짐 등).</summary>
        public Func<CloudSaveScenarioContext, Awaitable> AfterInit;
    }

    /// <summary>샘플 씬의 저장 엣지케이스 시나리오 (SPEC 6.5). 가짜 클라우드와 실제 기기 파일로 흉내 낸다.</summary>
    public static class CloudSaveEdgeCaseScenarios
    {
        public static readonly IReadOnlyList<CloudSaveEdgeCaseScenario> All = new[]
        {
            new CloudSaveEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상",
                Steps = "적용 → '보석 +10 저장' → '불러오기'",
                Expected = "저장 버전 +1, 클라우드까지 올림(Uploaded). 불러오기는 사본(Local)과 같은 내용",
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "첫 실행", Title = "저장 없음 (사본, 클라우드 비움)",
                Steps = "적용 → '불러오기'",
                Expected = "성공에 저장 없음. 새 게임으로 시작",
                AfterInit = c => { Wipe(c); return Done(); },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "오프라인", Title = "오프라인 저장 → 다시 연결",
                Steps = "적용 → '보석 +10 저장' → '클라우드 다시 연결' → '동기화'",
                Expected = "오프라인 저장은 사본에만(업로드 대기 1). 다시 연결 뒤 동기화로 올림(대기 0)",
                BeforeInit = cloud => cloud.Offline = true,
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "다른 기기", Title = "다른 기기가 더 새로 저장함",
                Steps = "적용 → '보석 +10 저장' → '불러오기' → '보석 +10 저장'",
                Expected = "첫 저장은 덮어쓰지 않고 NotReady(SAVE_CONFLICT). 불러오기는 클라우드(Cloud, other-device). 그 뒤 저장은 성공",
                AfterInit = async c =>
                {
                    await EnsureSaved(c, 100);
                    FakeCloud.WriteFromOtherDevice(c.PlayerKey, c.PlayerId, SampleSaveData.Slot, SampleSaveData.Write(777, 9), 1, SampleSaveData.FormatVersion);
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "충돌", Title = "같은 저장 버전에 다른 내용",
                Steps = "'충돌 때' 선택 → 적용 → '불러오기'",
                Expected = "어느 쪽을 쓸지 묻는다(로그). 이 기기를 고르면 새 버전으로 다시 올려 다음엔 묻지 않음",
                AfterInit = async c =>
                {
                    await EnsureSaved(c, 200);
                    // 이 기기 사본을 rev n+1로 오프라인 저장한 것처럼 만들고, 클라우드도 rev n+1에 다른 내용을 둔다.
                    c.Cloud.Offline = true;
                    await PlatformCloudSave.Service.SaveAsync(SampleSaveData.Slot, SampleSaveData.Write(210, 2));
                    c.Cloud.Offline = false;
                    FakeCloud.WriteFromOtherDevice(c.PlayerKey, c.PlayerId, SampleSaveData.Slot, SampleSaveData.Write(999, 5), 1, SampleSaveData.FormatVersion);
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "파일", Title = "사본이 깨짐 (쓰는 중 꺼짐)",
                Steps = "적용 → '불러오기'",
                Expected = "백업(바로 전 저장)을 읽고 본 파일을 고친다. 경고 로그",
                AfterInit = async c =>
                {
                    await EnsureSaved(c, 300);
                    await PlatformCloudSave.Service.SaveAsync(SampleSaveData.Slot, SampleSaveData.Write(310, 3));
                    c.Cloud.Offline = true; // 클라우드로 덮지 않고 백업으로 복구하는지 본다
                    File.WriteAllText(SampleBackend.SaveSlots.PathOf(c.PlayerKey, SampleSaveData.Slot), "cloudsave v1\nformat:2\nrevis");
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "파일", Title = "사본과 백업 모두 깨짐",
                Steps = "적용 → '불러오기'",
                Expected = "클라우드 사본(Cloud)을 쓰고 기기 사본을 다시 만든다",
                AfterInit = async c =>
                {
                    await EnsureSaved(c, 400);
                    var main = SampleBackend.SaveSlots.PathOf(c.PlayerKey, SampleSaveData.Slot);
                    File.WriteAllText(main, "garbage");
                    File.WriteAllText(Path.ChangeExtension(main, ".bak"), "garbage");
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "형식", Title = "새 버전 게임이 저장함 (미래 형식)",
                Steps = "적용 → '불러오기'",
                Expected = "읽지 않고 NotSupported(SAVE_FUTURE_FORMAT). 업데이트 안내",
                AfterInit = async c =>
                {
                    await EnsureSaved(c, 500);
                    FakeCloud.WriteFromOtherDevice(c.PlayerKey, c.PlayerId, SampleSaveData.Slot, "{\"gems\":500,\"v\":9}", 1, 9);
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "형식", Title = "이전 형식 저장 (형식 1 → 2 변환)",
                Steps = "적용 → '불러오기' → '보석 +10 저장'",
                Expected = "\"gems:50\"을 \"gems=50;stage=1\"로 변환(변환 1단계). 다음 저장은 형식 2",
                AfterInit = c =>
                {
                    Wipe(c);
                    var v1 = new SaveEnvelope(1, 1, DateTime.UtcNow, "old-version", c.PlayerId, "gems:50");
                    SampleBackend.SaveSlots.Write(c.PlayerKey, SampleSaveData.Slot, v1.Serialize());
                    return Done();
                },
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "실패", Title = "클라우드 쓰기 실패 (용량 초과)",
                Steps = "적용 → '보석 +10 저장'",
                Expected = "사본에는 저장, Uploaded 아님, 업로드 대기 1(FAKE_WRITE 경고)",
                BeforeInit = cloud => cloud.FailWrite = true,
            },
            new CloudSaveEdgeCaseScenario
            {
                Code = "실패", Title = "클라우드 응답 없음 (10초 제한)",
                Steps = "적용 → '보석 +10 저장' → 10초 기다림",
                Expected = "제한 시간 뒤 사본에만 저장(Uploaded 아님). 불러오기는 오프라인으로 사본",
                AfterInit = c => { c.Cloud.Hang = true; return Done(); },
            },
        };

        public static async Awaitable<string> ApplyAsync(CloudSaveEdgeCaseScenario scenario, Action onBuilt = null)
        {
            PlatformCloudSave.Configure(SampleSaveData.CreateFormat(), SampleBackend.SaveSlots);
            PlatformAchievements.Configure(SampleSaveData.Achievements, SampleBackend.AchievementRecords);
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);

            var before = FakeCloudSaveProvider.Latest;
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            var cloud = FakeCloudSaveProvider.Latest;
            onBuilt?.Invoke();
            if (cloud == null || ReferenceEquals(cloud, before))
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId();
                return "<color=#ffb74d>저장 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 설정 창에서 저장에 fake를 적용하세요.";
            }

            cloud.ResetScenario();
            scenario.BeforeInit?.Invoke(cloud);
            var init = await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            if (!init.IsSuccess) return $"초기화: {init.Error}";

            if (scenario.AfterInit != null)
            {
                var player = PlatformServices.Player.PlayerId;
                await scenario.AfterInit(new CloudSaveScenarioContext { Cloud = cloud, PlayerKey = player ?? "_guest", PlayerId = player });
            }

            return string.Empty;
        }

        public static async Awaitable SimulateRestartAsync(Action onBuilt = null)
        {
            PlatformCloudSave.Configure(SampleSaveData.CreateFormat(), SampleBackend.SaveSlots);
            PlatformAchievements.Configure(SampleSaveData.Achievements, SampleBackend.AchievementRecords);
            PlatformAuth.Configure(SampleBackend.Auth, SampleBackend.AuthSessions);
            PlatformServices.Player.SetPlayerId(null);
            PlatformServices.Build();
            onBuilt?.Invoke();
            await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
        }

        /// <summary>사본과 클라우드에 저장이 하나 있게 한다.</summary>
        private static async Awaitable EnsureSaved(CloudSaveScenarioContext c, int gems)
        {
            Wipe(c);
            await PlatformCloudSave.Service.SaveAsync(SampleSaveData.Slot, SampleSaveData.Write(gems, 1));
        }

        private static void Wipe(CloudSaveScenarioContext c)
        {
            SampleBackend.SaveSlots.Delete(c.PlayerKey, SampleSaveData.Slot);
            FakeCloud.Remove(c.PlayerKey, SampleSaveData.Slot);
        }

        private static Awaitable Done() => AwaitableUtil.CompletedVoid();
    }
}
