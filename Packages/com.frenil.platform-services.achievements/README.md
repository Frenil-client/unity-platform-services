# Frenil Platform Services - Achievements

업적 카테고리. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 기록 규칙(진행도는 줄지 않음, 달성은 한 번), 기기 기록과 반영 대기, 다른 기기 달성 합치기, 가짜 플랫폼 `fake`, EditMode 테스트, 테스트 씬 업적 창. Steam 제공사(에디터에서 앱 480 검증).

## 제공사

| ID | SDK | 플랫폼 | 상태 |
|---|---|---|---|
| `fake` | 없음 | 전체 | 가짜 플랫폼(Steam 자리). 오프라인, 반영 실패, 응답 없음, 지연, 다른 기기 달성 흉내 |
| `steam` | Steamworks.NET | Windows | 구현 (AppID 480의 Spacewar 업적, 달성 여부만, 에디터 검증). [매뉴얼](Documentation~/providers/steam.md) |

Android, WebGL은 제공사가 없어 `IsSupported == false`다. 게임 UI는 업적 버튼을 숨긴다. GPGS 업적은 같은 방법(`AchievementProviderBase`)으로 붙인다.

## 흐름

```
UnlockAsync(id) / ReportProgressAsync(id, n) / IncrementAsync(id)
 1. 정의 확인          정의에 없으면 Sdk(ACH_UNKNOWN)
 2. 기기 기록          진행도는 줄지 않고 목표에서 멈춘다. 이미 달성이면 아무것도 안 하고 성공
 3. 저장 + 달성 알림    이번에 달성했으면 Unlocked 이벤트와 공통 이벤트 achievement_unlocked (한 번)
 4. 플랫폼 반영        실패하거나 늦으면(제한 시간 10초) 반영 대기로 남고, 초기화와 SyncAsync 때 다시 보낸다
```

- 초기화 때 플랫폼 상태를 받아 다른 기기에서 달성한 것을 합친다(알림 없음).
- 기록은 사용자마다 따로 두고, 사용자가 바뀌면 그 사용자의 기록을 다시 읽는다.
- `ResetAllAsync`는 개발 빌드에서만 된다.

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Achievements.Core`, `Frenil.PlatformServices.Achievements`를 참조한다.

```csharp
// 시작 때 한 번. 에셋(AchievementTableAsset)이나 코드로 정의한다. Steam API 이름이 다르면 platformId에 적는다.
PlatformAchievements.Configure(new[]
{
    new AchievementDefinition("first_purchase", 1, "ACH_WIN_ONE_GAME"),
    new AchievementDefinition("watch_ads", 5),
});
await PlatformServices.InitializeAsync();

await PlatformAchievements.Service.UnlockAsync("first_purchase");
await PlatformAchievements.Service.IncrementAsync("watch_ads");
```

분석 스키마에 `AddPlatformEvents()`를 넣었으면 달성이 `achievement_unlocked`로 따로 코드 없이 기록된다.
