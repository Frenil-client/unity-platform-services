# 분석 (analytics)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.analytics` · 서비스 `IAnalyticsService` · 제공사 fake, fake-b, local-log, firebase, firebase-web

게임이 정한 이벤트 정의(스키마)에 맞는 이벤트만 **수집 동의를 받은 뒤** 모든 분석 제공사로 동시에 보냅니다. 제공사마다 이벤트 이름을 바꾸는 매핑이 있고, 한 제공사가 실패하거나 느려도 나머지는 계속 보냅니다.

## 연결

```csharp
var schema = new AnalyticsSchema()
    .AddPlatformEvents()                                   // login, ad_reward_granted, purchase_completed, ...
    .Define("stage_cleared", new ParamDefinition("stage", ParamType.Int, required: true));
PlatformAnalytics.Configure(schema);                       // 에셋으로 두려면 AnalyticsSchemaAsset
```

## 보내기 흐름

![분석 사용](diagrams/analytics.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「분석 사용」 페이지

## 사용

```csharp
var analytics = PlatformAnalytics.Service;
if (analytics.Consent == ConsentState.Unknown)
    analytics.SetConsent(await AskConsentAsync() ? ConsentState.Granted : ConsentState.Denied);

analytics.Track("stage_cleared", new Dictionary<string, object> { { "stage", 3 } });   // 결과를 기다리지 않음
var report = await analytics.TrackAsync("stage_cleared", parameters);                    // 제공사별 결과가 필요할 때

analytics.Tracked += r => Debug.Log(r);               // 공통 이벤트까지 포함한 모든 기록 결과
var issues = analytics.CheckMappings();               // 개발 중: 제공사별 매핑 누락, 이름 규칙 위반
```

- 로그인, 광고 보상, 구매, 업적, 콘텐츠 다운로드는 각 카테고리가 공통 이벤트로 내보냅니다. 스키마에 `AddPlatformEvents()`를 넣으면 게임 코드 없이 기록됩니다.
- 분석이 초기화되기 전에 나간 공통 이벤트(자동 로그인의 `login`)는 대기열에 두었다가 기록합니다.
- 동의 전에는 SDK 자체 수집도 끕니다(Firebase).

제공사별 SDK 연결: [`Documentation~/providers`](../../../Packages/com.frenil.platform-services.analytics/Documentation~/providers) · 테스트 씬 시나리오 12개: [테스트 씬](../test-scene.md#카테고리별-창)
