# Frenil Platform Services - Analytics

분석 카테고리. 한 번의 `Track`이 프로필에 적은 **모든 분석 제공사로 동시에** 간다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 1단계(스키마, 이름 매핑과 검사, 수집 동의, 동시 전송, 공통 이벤트 통로 수신, fake 제공사 둘, EditMode 테스트), 2단계(`local-log`, 테스트 씬 분석 창과 시나리오, 초기화 전 동의, 공통 이벤트 대기열) 완료. Firebase, Adjust는 Android 단계(M4).

## 제공사

| ID | SDK | 플랫폼 | 상태 |
|---|---|---|---|
| `fake`, `fake-b` | 없음 | 전체 | 둘을 함께 적용해 "제공사 하나만 실패"를 재현한다. 초기화 실패, 전송 실패, 응답 없음, 지연, 매핑 누락, Firebase 이름 규칙 |
| `firebase` | Firebase Unity SDK (UPM .tgz) | Android | 어댑터만 (`[미검증]`, 이름 규칙: 영문자 시작, 40자, `firebase_`·`google_`·`ga_` 금지). [매뉴얼](Documentation~/providers/firebase.md) |
| `firebase-web` | Firebase JS SDK 10.14.1 (CDN) | WebGL | 브리지와 어댑터 (GA4, `[미검증]`). [매뉴얼](Documentation~/providers/firebase-web.md) |
| `adjust` | Adjust Unity SDK | Android | 예정 (공통 이름 → 대시보드 이벤트 토큰 표, sandbox만) |
| `local-log` | 없음 | 전체 (Windows/Steam용) | JSON Lines 파일 기록. 데스크톱용 Firebase Analytics가 없어 대신 쓴다. 매뉴얼 `Documentation~/providers/local-log.md` |

## 흐름

```
Track(eventName, params)
 1. 수집 동의 확인        동의 전(Unknown)·거절(Denied)이면 버린다. 보관했다가 나중에 보내지 않는다
 2. 스키마 검사           스키마에 없는 이름, 필수 누락, 타입 불일치, 모르는 파라미터 → 아무 제공사로도 보내지 않음(개발 빌드 오류 로그)
 3. 제공사마다 이름 매핑   매핑이 없는 제공사는 건너뜀(개발 빌드 경고, 이벤트·제공사마다 한 번)
 4. 모든 제공사로 동시 전송 하나가 실패하거나 늦어도(제한 시간 5초) 나머지는 계속
```

- 초기화: 제공사를 병렬로 초기화하고, 성공한 제공사만 보낸다(`ActiveProviders`). 모두 실패하면 서비스가 실패한다.
- 사용자 ID: `PlatformServices.Player`가 바뀌면(로그인, 계정 바뀜, 로그아웃) 모든 제공사에 넘긴다.
- 수집 동의: `SetConsent`로 바꾸고 저장한다(다음 실행에도 남는다). 동의하지 않으면 SDK 자체 수집도 끈다(`SetCollectionEnabled`). 서비스 초기화 전에도 `Consent`를 읽고 `SetConsent`할 수 있어, 게임은 초기화 전에 동의를 묻는다.
- 디버그 화면: `Tracked`가 Track 한 번마다(버림, 거절, 공통 이벤트 포함) 제공사별 결과를 알린다.
- **공통 이벤트 통로:** 광고·결제·계정·업적 패키지는 분석 패키지를 참조하지 않고 결과를 `PlatformEvents`로 내보낸다. 분석은 그중 **게임 스키마에 있는 이벤트만** 기록한다. 자동 로그인처럼 분석 초기화 전에 나간 이벤트는 통로가 쌓아 뒀다가(최근 64개) 분석이 준비되면 넘긴다.

| 공통 이벤트 | 내보내는 곳 | 파라미터 |
|---|---|---|
| `login` | 계정: 로그인, 계정 바뀜, 오프라인 이어 쓰기 | `provider`, `new_player`, `offline` |
| `ad_reward_granted` | 광고: 서버가 보상 지급을 확인 | `placement`, `provider`, `amount` |
| `purchase_completed` | 결제: 서버가 지급을 확인(구매 확정만 다시 한 복구는 내보내지 않음) | `product_id`, `provider`, `recovered` |
| `achievement_unlocked` | 업적: 이 기기에서 달성(한 번) | `achievement_id`, `provider` |
| `content_downloaded` | 리소스: 라벨을 끝까지 받음 | `label`, `provider`, `bytes` |

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Analytics.Core`, `Frenil.PlatformServices.Analytics`를 참조한다.

```csharp
// 시작 때 한 번 (서비스 초기화 전). 에셋(AnalyticsSchemaAsset)이나 코드로 정의한다.
var schema = new AnalyticsSchema()
    .AddPlatformEvents()                                   // 로그인, 광고 보상, 구매, 업적을 따로 코드 없이 기록
    .Define("stage_cleared",
        new ParamDefinition("stage", ParamType.Int, required: true),
        new ParamDefinition("time", ParamType.Float));
PlatformAnalytics.Configure(schema);

// 동의는 초기화 전에 묻는다(처음 한 번). 답은 저장된다.
if (PlatformAnalytics.Service.Consent == ConsentState.Unknown)
    PlatformAnalytics.Service.SetConsent(await AskConsentAsync() ? ConsentState.Granted : ConsentState.Denied);

await PlatformServices.InitializeAsync();

// 게임 코드
PlatformAnalytics.Service.Track("stage_cleared", new Dictionary<string, object> { { "stage", 3 }, { "time", 41.2f } });
```

스키마를 주지 않으면 공통 이벤트 네 개만 받는다.

## 새 제공사 붙이기

`AnalyticsProviderBase`를 상속한다. 서비스가 동의, 스키마, 매핑을 끝낸 뒤 `SendAsync(매핑된 이름, 파라미터)`를 부른다.

- 이름을 그대로 쓰는 SDK(Firebase): `Mapping`은 기본(`Identity`), `NameRule`에 이름 규칙을 준다.
- 토큰을 쓰는 SDK(Adjust): `Mapping`에 공통 이름 → 토큰 표(`EventMapping.Table().Map(...)`)를 돌려준다. 표에 없는 이벤트는 그 제공사로 가지 않는다.
- `CheckMappings()`가 제공사마다 매핑 누락과 이름 규칙 위반을 돌려준다. EditMode 테스트에서 게임 스키마로 불러 누락을 막는다.
