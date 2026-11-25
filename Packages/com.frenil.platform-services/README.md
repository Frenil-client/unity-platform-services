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

카테고리는 필요한 것만 고른다. 설정 창(**Window ▸ Frenil ▸ Platform Services**)에서 카테고리를 누르면 공통 패키지와 같은 저장소, 같은 버전으로 설치한다.

## 게임이 연결할 서버

지급과 검증은 서버가 확인한 뒤에만 한다. 아래 세 카테고리는 게임 서버 API를 연결해야 동작하고, 연결하지 않으면 그 기능이 `NotSupported`로 끝난다. 나머지는 서버 없이 동작한다.

| 카테고리 | 연결 | 서버가 하는 일 |
|---|---|---|
| 계정 | `PlatformAuth.Configure(IAuthBackend)` | 제공사 토큰 검증, 게임 사용자 ID 발급 |
| 광고(보상) | `PlatformAds.ConfigureRewards(IAdRewardBackend)` | 시청 ID로 한 번만 보상 지급 |
| 결제 | `PlatformPurchase.Configure(IPurchaseBackend)` | 주문, 영수증 확인, 거래 ID로 한 번만 지급 |
| 분석, 저장, 업적, 리소스 | 없음 | |

## 적용 확인 (선택)

`com.frenil.platform-services.testing`은 출시용이 아니라 카테고리가 제대로 붙었는지 확인하는 도구다. 위 세 서버를 흉내 내는 가짜 서버와 카테고리별 엣지케이스 테스트 씬(샘플)이 들어 있다. 카테고리 적용을 확인할 필요가 없으면 받지 않는다.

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

1. 설정 창 첫 화면 "현재 빌드 대상"에서 **설정 에셋 만들기**(`Resources/PlatformServicesConfig`)와 빌드 대상 프로필 **만들기**를 누른다. (`Create > Frenil > Platform Services > Profile / Config`로 직접 만들어도 된다.)
2. 카테고리를 눌러 쓸 제공사를 **적용**한다. 여러 제공사를 쓰는 카테고리는 ▲▼로 우선순위를 바꾼다. 가짜 제공사(fake)는 "테스트용" 절에 있다.
3. 게임 시작 때 한 번 초기화한다.

```csharp
var result = await PlatformServices.InitializeAsync();
var ads = PlatformServices.Get<IAdService>();
if (ads.IsSupported && ads.IsReady("reward_daily"))
{
    var show = await ads.ShowRewardedAsync("reward_daily");
}
```

## 게임 asmdef

게임 코드를 asmdef로 나누지 않았으면(Assembly-CSharp) 참조를 적을 필요가 없다. 패키지 어셈블리가 모두 자동 참조다. asmdef를 쓰면 쓰는 카테고리마다 두 개와 공통 두 개를 참조한다. 설정 창 첫 화면 **게임 어셈블리 참조**에서 asmdef를 고르고 **참조 넣기**를 누르면 고른 카테고리 것만 넣는다.

| 무엇 | 어셈블리 |
|---|---|
| 공통 (항상) | `Frenil.PlatformServices.Core`, `Frenil.PlatformServices` |
| 카테고리 X | `Frenil.PlatformServices.X.Core`(순수 로직: 정의, 스키마, 형식 타입), `Frenil.PlatformServices.X`(서비스). X = `Auth`, `Analytics`, `Ads`, `Purchase`, `CloudSave`, `Achievements`, `Content` |
| 적용 확인용 가짜 서버 (선택) | `Frenil.PlatformServices.Testing.Auth`, `.Testing.Ads`, `.Testing.Purchase` |

제공사 어셈블리(AdMob, Steam 등)는 참조하지 않는다. 프로필로 고르면 실행 중에 등록된다.

- 쓸 제공사가 없는 카테고리는 `IsSupported == false`인 서비스가 들어간다. null을 돌려주지 않는다.
- 결과는 예외 대신 `Result` / `Result<T>`로 돌려준다.
