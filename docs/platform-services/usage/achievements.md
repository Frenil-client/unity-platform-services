# 업적 (achievements)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.achievements` · 서비스 `IAchievementService` · 제공사 fake, steam

업적을 **기기 기록에 먼저** 남기고 플랫폼(Steam 등)에 반영합니다. 진행도는 줄지 않고 목표에서 멈추며, 달성은 한 번입니다. 플랫폼에 닿지 않으면 반영 대기로 두었다가 다시 보냅니다. 제공사는 하나만 씁니다.

## 연결

```csharp
PlatformAchievements.Configure(new[]
{
    new AchievementDefinition("first_purchase", 1, "ACH_WIN_ONE_GAME"),   // 공통 ID, 목표, 플랫폼 이름(Steam API 이름)
    new AchievementDefinition("watch_ads", 3),
});
```

## 기록 흐름

![업적 사용](diagrams/achievements.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「업적 사용」 페이지

초기화 때는 플랫폼 상태를 받아 기기 기록과 합칩니다. 다른 기기에서 달성한 업적은 높은 쪽을 남기고, 알림은 다시 하지 않습니다.

## 사용

```csharp
var achievements = PlatformAchievements.Service;
achievements.Unlocked += state => Toast($"업적 달성: {state.Id}");

await achievements.UnlockAsync("first_purchase");
await achievements.IncrementAsync("watch_ads");

foreach (var a in achievements.All) AddRow(a.Id, a.Progress, a.Target, a.Unlocked, a.Pending);
var sent = await achievements.SyncAsync();    // 반영 대기를 지금 보냄
```

- 업적을 보여 주지 않는 플랫폼(Android, WebGL 프로필)에서는 `IsSupported == false`입니다. 게임 코드는 그대로 둡니다.
- Steam은 달성만 Steam에 올리고 진행도는 기기 기록입니다.
- `ResetAllAsync`는 개발 빌드에서만 씁니다.

제공사별 SDK 연결: [`Documentation~/providers`](../../../Packages/com.frenil.platform-services.achievements/Documentation~/providers) · 테스트 씬 시나리오 8개: [테스트 씬](../test-scene.md#카테고리별-창)
