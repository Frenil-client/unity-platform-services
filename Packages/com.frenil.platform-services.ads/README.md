# Frenil Platform Services - Ads

보상형 광고 카테고리. 제공사를 하나만 쓰거나 여러 개를 우선순위 순서로 함께 쓴다.

공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

## 제공사

| ID | SDK | 플랫폼 | 매뉴얼 |
|---|---|---|---|
| `admob` | Google Mobile Ads | Android | [admob.md](Documentation~/providers/admob.md) |
| `unity-ads` | Unity Ads 또는 LevelPlay | Android | [unity-ads.md](Documentation~/providers/unity-ads.md) |
| `applovin` | AppLovin MAX | Android | [applovin.md](Documentation~/providers/applovin.md) |
| `fake`, `fake-a`, `fake-b` | 없음 | 전체 | 에디터와 테스트용. 설정 에셋 `FakeAdSettings`로 실패를 주입한다 |

각 제공사는 해당 SDK가 설치돼 있을 때만 컴파일된다. SDK가 없는 제공사는 오류 없이 빠지고, 프로필에 적혀 있으면 개발 빌드에서 경고 후 건너뛴다.

## 여러 제공사를 함께 쓸 때

- 프로필의 광고 제공사 목록 순서가 우선순위다.
- 표시 요청 때 준비된 첫 제공사가 표시한다. 표시에 실패하면 같은 요청 안에서 다음 준비된 제공사로 넘긴다.
- 사용자가 중간에 닫으면 다음 제공사로 넘기지 않는다.
- 결과의 `ProviderId`가 실제로 표시한 제공사, `WatchId`가 보상 지급 중복 방지 키다.

AdMob, AppLovin MAX, LevelPlay는 각자 미디에이션 플랫폼이다. 이 패키지의 우선순위 대체는 SDK 내부 미디에이션을 대신하지 않는다. 자세한 주의점은 [index.md](Documentation~/index.md).

## 사용

```csharp
var ads = PlatformAds.Service;
if (!ads.IsSupported) { HideAdButton(); return; }

await ads.LoadAsync("reward_daily");
var result = await ads.ShowRewardedAsync("reward_daily");
if (result.IsSuccess && result.Value.Outcome == AdShowOutcome.Completed)
{
    // result.Value.WatchId로 서버에 보상을 요청한다.
}
```
