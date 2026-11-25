# 광고 (ads, 보상형)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.ads` · 서비스 `IAdService` · 제공사 fake, fake-a, admob, yandex

보상형 광고를 **우선순위 대체**로 보여 줍니다. 1순위가 불러오기나 표시에 실패하면 같은 요청 안에서 2순위로 넘어갑니다. 보상은 클라이언트가 주지 않고, 시청 ID를 **게임 서버가 확인한 뒤** 한 번만 지급합니다.

## 연결

```csharp
var rewards = PlatformAds.ConfigureRewards(myServer);   // IAdRewardBackend: 시청 ID로 한 번만 지급
rewards.Granted += grant => Toast($"늦었던 보상 {grant.Amount}");   // 지난 실행에서 확인이 늦었던 보상
```

## 보기에서 지급까지

![보상형 광고 사용](diagrams/ads.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「보상형 광고 사용」 페이지

## 사용

```csharp
var ads = PlatformAds.Service;
if (!ads.IsReady("reward_daily")) { var load = await ads.LoadAsync("reward_daily"); if (!load.IsSuccess) return; }

var shown = await ads.ShowRewardedAsync("reward_daily");
if (!shown.IsSuccess || shown.Value.Outcome != AdShowOutcome.Completed) return;   // 끝까지 봐야 보상

var claim = await PlatformAds.ClaimRewardAsync(shown.Value);
if (claim.IsSuccess) await RefreshWalletFromServerAsync(); // 서버가 지급한 잔액을 조회해 UI에 반영
else if (claim.Error.Kind == ErrorKind.Pending) Toast("보상 확인 중. 확인되면 지급됩니다.");
```

| 결과 | 뜻 |
|---|---|
| `ShowRewardedAsync` → `NotReady` | 다른 광고를 표시하는 중(두 번째 광고는 띄우지 않음) |
| `ClaimRewardAsync` → `NotReady` | 사용자 ID 없음(로그인 전). 서버에 보내지 않음 |
| `ClaimRewardAsync` → `Pending` | 서버 확인이 늦음. 대기열에 남아 다음 로그인 때 자동 지급, `Granted`로 알림 |
| 성공, `AlreadyGranted == true` | 응답 유실 뒤 재시도에서 서버가 "이미 지급함"이라고 답함. 중복 지급 없음 |

- 광고가 떠 있는 동안 앱이 멈춘 시간은 시간 제한에서 뺍니다.
- 제공사별 상태는 `GetProviderStatuses(placement)`로 봅니다(설정 창과 테스트 씬이 씀).

제공사별 SDK 연결: [`Documentation~`](../../../Packages/com.frenil.platform-services.ads/Documentation~) · 테스트 씬 시나리오 20개: [테스트 씬](../test-scene.md#카테고리별-창)
