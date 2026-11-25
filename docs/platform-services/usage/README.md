# 카테고리 사용법

[← README](../../../README.md) · [테스트 씬](../test-scene.md) · [Lobby Flow 플랫폼 기능](../../lobby-flow/lobby-demo.md)

외부 프로젝트에서 설정하고 호출하고 정리하는 순서를 흐름도로 정리했습니다. 청록색 사각형은 게임 코드의 호출과 처리, 회색 사각형은 자동 처리 또는 종료 경로, 마름모는 게임이 확인할 조건입니다.

[draw.io 편집 원본](diagrams/platform-services-usage.drawio)은 11개 페이지로 구성되어 있습니다. [편집과 내보내기](diagrams/README.md)를 참고하세요.

1. **초기화 전에 연결합니다.** `PlatformX.Configure(...)`로 게임 서버, 이벤트 정의, 저장 형식 같은 게임 쪽 정보를 넘깁니다.
2. **한 번 초기화합니다.** `PlatformServices.InitializeAsync()`가 설치된 카테고리를 순서대로 초기화합니다.
3. **서비스를 부릅니다.** `PlatformX.Service`(또는 `PlatformServices.Get<IXService>()`)의 작업 결과를 확인합니다. 일반 작업은 `Result`를 사용하며, 분석은 `TrackReport`, 복구는 처리 건수, 핸들 묶음 로드는 리소스 또는 null을 반환합니다. `Result<T>.Value`는 반드시 성공 확인 후 읽습니다.

| 카테고리 | 페이지 | 연결 (초기화 전) | 서비스 |
|---|---|---|---|
| 계정 | [auth.md](auth.md) | `PlatformAuth.Configure(IAuthBackend)` | `IAuthService` |
| 분석 | [analytics.md](analytics.md) | `PlatformAnalytics.Configure(스키마)` | `IAnalyticsService` |
| 광고(보상형) | [ads.md](ads.md) | `PlatformAds.ConfigureRewards(IAdRewardBackend)` | `IAdService` |
| 결제 | [purchase.md](purchase.md) | `PlatformPurchase.Configure(IPurchaseBackend)` | `IPurchaseService` |
| 저장 | [cloudsave.md](cloudsave.md) | `PlatformCloudSave.Configure(SaveFormat)` | `ICloudSaveService` |
| 업적 | [achievements.md](achievements.md) | `PlatformAchievements.Configure(정의)` | `IAchievementService` |
| 리소스 | [content.md](content.md) | `PlatformContent.Configure(시작 라벨)` | `IContentService` |

## 공통 초기화

![공통 초기화](diagrams/initialization.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「공통 초기화」 페이지

- 설치된 카테고리에 쓸 제공사가 없으면 `IsSupported == false`입니다. UI는 지원 여부와 상태에 맞게 숨기거나 비활성화합니다.
- 계정 패키지를 사용하지 않는 게임은 서버가 정한 사용자 ID를 `PlatformServices.Player.SetPlayerId(id)`로 연결합니다. 광고 보상과 결제에는 이 ID가 필요합니다.
- 구매·광고 복구는 백그라운드로 시작합니다. 초기화 완료를 복구 완료로 간주하지 말고 `Granted`로 화면을 갱신합니다.
- 이름 있는 핸들러로 구독하고 소유 객체가 종료될 때 해제합니다. 초기화 전에 구독해야 자동 로그인과 복구 알림을 놓치지 않습니다.
- 한 카테고리의 초기화가 실패해도 나머지 카테고리는 계속 초기화합니다. `InitializeAsync`의 결과에 실패한 카테고리가 적힙니다.
- 리소스 카테고리는 로그인 전 시작 패치를 위해 `InitializeAsync` 전에 불러도 스스로 먼저 초기화합니다.

## 결과 읽기

```csharp
var result = await PlatformPurchase.Service.PurchaseAsync("gem_100");
if (result.IsSuccess) { /* result.Value */ }
else switch (result.Error.Kind)
{
    case ErrorKind.Cancelled:    /* 사용자가 닫음. 안내 없이 끝 */ break;
    case ErrorKind.Pending:      /* 확인 중. 나중에 자동으로 끝남 */ break;
    case ErrorKind.Network:      /* 서버나 SDK에 닿지 않음. 다시 시도 */ break;
    case ErrorKind.NotReady:     /* 지금은 못 함(연타, 다른 작업 중, 사용자 없음) */ break;
    case ErrorKind.NotSupported: /* 이 플랫폼에 없음 */ break;
    default:                     /* Backend(서버 거절), Sdk(SDK 오류). result.Error.SdkCode로 자세히 */ break;
}
```

`ServiceError`에는 `Kind`, `Message`, `ProviderId`(어느 제공사에서 났는지), `SdkCode`(`DAILY_LIMIT`, `SAVE_CONFLICT` 같은 세부 코드)가 있습니다.

## 공통 이벤트

카테고리끼리는 서로 참조하지 않습니다. 결과를 공통 이벤트 통로로 내보내고, 분석 카테고리가 게임의 이벤트 정의에 있는 것만 기록합니다. 게임 코드가 따로 보낼 필요가 없습니다.

![공통 이벤트와 분석](diagrams/events.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「공통 이벤트와 분석」 페이지
