# Frenil Platform Services - Ads

보상형 광고 카테고리. 제공사를 하나만 쓰거나 여러 개를 우선순위 순서로 함께 쓴다.

공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

**처음 붙인다면 [광고 세팅 매뉴얼](Documentation~/setup.md)을 순서대로 따라간다.** 패키지 설치부터 SDK, 설정 창, 게임 코드, 서버 연결, 테스트, 출시 전 확인까지 한 문서에 있다.

## 제공사

| ID | SDK | 플랫폼 | 매뉴얼 |
|---|---|---|---|
| `admob` | Google Mobile Ads | Android | [admob.md](Documentation~/providers/admob.md) |
| `yandex` | Yandex Mobile Ads (UPM, OpenUPM) | Android | [yandex.md](Documentation~/providers/yandex.md) |
| `fake`, `fake-a`, `fake-b` | 없음 | 전체 | 에디터와 테스트용. 설정 에셋 `FakeAdSettings`로 실패를 주입한다 |

각 제공사는 해당 SDK가 설치돼 있을 때만 컴파일된다. SDK가 없는 제공사는 오류 없이 빠지고, 프로필에 적혀 있으면 개발 빌드에서 경고 후 건너뛴다.

## 여러 제공사를 함께 쓸 때

- 프로필의 광고 제공사 목록 순서가 우선순위다.
- 표시 요청 때 준비된 첫 제공사가 표시한다. 표시에 실패하면 같은 요청 안에서 다음 준비된 제공사로 넘긴다.
- 사용자가 중간에 닫으면 다음 제공사로 넘기지 않는다.
- 결과의 `ProviderId`가 실제로 표시한 제공사, `WatchId`가 보상 지급 중복 방지 키다.

AdMob 같은 광고 SDK는 대부분 자체 미디에이션 플랫폼이다. 이 패키지의 우선순위 대체는 SDK 내부 미디에이션을 대신하지 않는다. 자세한 주의점은 [index.md](Documentation~/index.md).

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Ads.Core`, `Frenil.PlatformServices.Ads`를 참조한다 (결과 타입과 보상 대기열 타입이 Core 어셈블리에 있다).

```csharp
// 시작 때 한 번: 게임 서버의 보상 API를 연결하고, 지난 실행에서 남은 보상을 보낸다.
var rewards = PlatformAds.ConfigureRewards(myRewardBackend);   // IAdRewardBackend 구현
rewards.Granted += grant => ShowRewardPopup(grant);            // 나중에 확인된 보상
await PlatformServices.InitializeAsync();
await rewards.ProcessPendingAsync();

// 광고 버튼
var ads = PlatformAds.Service;
if (!ads.IsSupported) { HideAdButton(); return; }

await ads.LoadAsync("reward_daily");
var shown = await ads.ShowRewardedAsync("reward_daily");
if (!shown.IsSuccess || shown.Value.Outcome != AdShowOutcome.Completed) return;

// 서버가 지급을 확인한 뒤에만 보상을 보여 준다.
var claim = await PlatformAds.ClaimRewardAsync(shown.Value);
if (claim.IsSuccess) ShowRewardPopup(claim.Value);
else if (claim.Error.Kind == ErrorKind.Pending) ShowToast("확인 중입니다. 확인되면 지급됩니다.");
```

- 서버는 같은 시청 ID(`WatchId`)를 한 번만 지급하고, 다시 오면 "이미 지급됨"으로 성공을 돌려줘야 한다.
- 엣지케이스 처리 규칙과 값은 [index.md](Documentation~/index.md)에 있다.
