# Frenil Platform Services (공통)

플랫폼 기능 카테고리(계정, 분석, 광고, 결제, 저장, 업적, 리소스)를 공통 인터페이스 뒤에 두는 패키지 묶음의 공통 패키지다. 이 패키지만으로는 기능이 없다. 필요한 카테고리 패키지를 함께 설치한다.

> 개발 중(0.x). 실결제 없음.

## 설치

UPM의 `dependencies`에는 Git URL을 적을 수 없어, 카테고리 패키지가 공통 패키지를 자동으로 끌어오지 못한다. **공통 패키지 줄을 항상 함께 적는다.** 빠뜨리면 컴파일 오류가 난다.

광고만 쓸 때:

```json
"com.frenil.platform-services": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#v0.1.0",
"com.frenil.platform-services.ads": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.ads#v0.1.0"
```

## 카테고리 패키지

| 패키지 | 서비스 |
|---|---|
| `com.frenil.platform-services.auth` | `IAuthService` |
| `com.frenil.platform-services.analytics` | `IAnalyticsService` |
| `com.frenil.platform-services.ads` | `IAdService` |
| `com.frenil.platform-services.purchase` | `IPurchaseService` |
| `com.frenil.platform-services.cloudsave` | `ICloudSaveService` |
| `com.frenil.platform-services.achievements` | `IAchievementService` |
| `com.frenil.platform-services.content` | `IContentService` (Addressables 원격 콘텐츠와 리소스 로드) |

## 사용

1. `Create > Frenil > Platform Services > Profile`로 빌드 대상별 프로필을 만들고, 카테고리마다 쓸 제공사 ID를 우선순위 순서로 적는다.
2. `Create > Frenil > Platform Services > Config`를 `Resources/PlatformServicesConfig`로 만들고 빌드 대상별 프로필을 연결한다.
3. 게임 시작 때 한 번 초기화한다.

```csharp
var result = await PlatformServices.InitializeAsync();
var ads = PlatformServices.Get<IAdService>();
if (ads.IsSupported && ads.IsReady("reward_daily"))
{
    var show = await ads.ShowRewardedAsync("reward_daily");
}
```

- 쓸 제공사가 없는 카테고리는 `IsSupported == false`인 서비스가 들어간다. null을 돌려주지 않는다.
- 결과는 예외 대신 `Result` / `Result<T>`로 돌려준다.
