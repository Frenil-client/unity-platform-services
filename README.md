# Unity Platform Services

계정, 분석, 광고, 결제, 저장, 업적, 리소스를 **카테고리 패키지**로 나눠, 게임에 필요한 기능만 골라 붙이는 Unity UPM 패키지 묶음입니다. 카테고리 안에서는 AdMob, Unity IAP, Firebase, Steam 같은 **제공사를 골라 끼웁니다.** 게임 코드는 `IAdService`, `IPurchaseService` 같은 인터페이스만 알고, 어떤 SDK 위에서 도는지는 빌드 대상별 프로필 에셋이 정합니다.

붙인 기능은 두 씬으로 확인합니다.

| | [테스트 씬](docs/platform-services/test-scene.md) | [Lobby Flow](docs/lobby-flow/lobby-demo.md) |
|---|---|---|
| 역할 | 카테고리를 하나씩 떼어 기능과 실패 상황을 재현하는 도구 | 일곱 카테고리를 한 게임 흐름에 붙인 데모 게임 |
| 보여 주는 것 | 응답 유실, 콜백 누락, 결제 직후 앱 종료 같은 엣지케이스 93개를 버튼 하나로 재현 | 로그인 → 광고 보상 → 상점 → 업적 → 챕터 콘텐츠 받기를 플레이어 입장에서 |
| 제공사 | 시나리오는 fake, 같은 씬을 실제 SDK 프로필로도 빌드 | Windows는 fake, Android는 AdMob·Yandex·Unity IAP·Addressables |
| 위치 | testing 패키지 샘플 | `Assets/LobbyFlow` |

| 테스트 씬 (Android) | Lobby Flow (Android) |
|---|---|
| <img src="docs/platform-services/media/test-scene-android.png" width="420" alt="Android 테스트 앱: 카테고리마다 지원 여부, 상태, 적용된 제공사"> | <img src="docs/lobby-flow/media/platform-lobby.png" width="420" alt="Android 로비: AdMob 테스트 광고를 보고 보석 30을 받은 뒤"> |
| 카테고리마다 상태와 적용된 제공사 | AdMob 테스트 광고를 보고 서버 지급으로 보석 30 |

## 카테고리와 제공사

| 카테고리 | 인터페이스 | 제공사 | 여러 제공사를 넣으면 |
|---|---|---|---|
| 계정 | `IAuthService` | fake, Steam, Firebase(Android), Firebase JS(WebGL) | 하나만 |
| 분석 | `IAnalyticsService` | fake, local-log, Firebase(Android), Firebase JS(WebGL) | 모두에 동시 전송 |
| 광고(보상형) | `IAdService` | fake, AdMob, Yandex Mobile Ads | 우선순위 대체 |
| 결제 | `IPurchaseService` | fake, Unity IAP, 웹 결제 흉내(web-sim) | 하나만 |
| 저장 | `ICloudSaveService` | fake, local-file, Steam Cloud | 하나만 |
| 업적 | `IAchievementService` | fake, Steam | 하나만 |
| 리소스 | `IContentService` | Addressables, fake | 하나만 |

실제 SDK 제공사는 모두 실행해서 확인했습니다. 어디서 무엇을 봤는지는 [검증 결과](#검증-결과)에 있습니다.

## 필요한 것만 골라 붙이기

### 1. 카테고리 설치

공통 패키지와 쓸 카테고리만 `Packages/manifest.json`에 넣습니다. 광고만 쓰는 게임이라면 두 줄입니다.

```json
"com.frenil.platform-services": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#main",
"com.frenil.platform-services.ads": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.ads#main"
```

UPM 패키지 의존성에는 Git 주소를 적을 수 없어, 공통 패키지 줄을 항상 함께 넣습니다. 설정 창(**Window ▸ Frenil ▸ Platform Services**)에서 카테고리를 누르면 같은 저장소, 같은 리비전으로 설치합니다. 카테고리 패키지끼리는 서로 참조하지 않아 하나만 설치해도 컴파일됩니다(빈 프로젝트에 카테고리를 하나씩 넣어 9개 조합 컴파일 확인).

### 2. 플랫폼마다 제공사 고르기

설정 창에서 빌드 대상별 프로필을 만들고 카테고리마다 제공사를 고릅니다. 제공사 어셈블리는 그 SDK 패키지가 있을 때만 컴파일되므로, SDK를 빼면 그 제공사만 조용히 빠집니다. 이 저장소의 프로필은 다음과 같습니다.

| 프로필 | 광고 | 결제 | 계정 | 분석 | 저장 | 업적 | 리소스 |
|---|---|---|---|---|---|---|---|
| Windows | fake | fake | fake | fake, local-log | fake | fake | fake |
| Steam | fake | fake | Steam | fake, local-log | Steam Cloud | Steam | fake |
| Android | AdMob > Yandex | Unity IAP | fake | fake, local-log | local-file | fake | Addressables |
| WebGL | fake | web-sim | Firebase JS | local-log, Firebase JS | local-file | 없음 | 없음 |

fake는 시나리오용으로 광고에 둘(`fake-a > fake`), 분석에 둘(`fake`, `fake-b`)이 들어 있습니다. 정확한 구성은 [테스트 씬 문서](docs/platform-services/test-scene.md#실제-제공사로-돌리기)에 있습니다.

카테고리가 프로필에 없으면 `IsSupported == false`인 빈 서비스가 돌아옵니다. 게임 코드는 분기 없이 그대로 둡니다.

### 3. 게임 코드

```csharp
// 초기화 전에: 게임 서버 연결과 이벤트 정의
PlatformAuth.Configure(myServer);              // 제공사 토큰 검증, 게임 사용자 ID
PlatformAds.ConfigureRewards(myServer);        // 시청 ID로 한 번만 보상
PlatformPurchase.Configure(myServer);          // 주문, 영수증 확인, 거래 ID로 한 번만 지급
PlatformAnalytics.Configure(schema);

await PlatformServices.InitializeAsync();      // 계정 → 자동 로그인 → 나머지 카테고리

var shown = await PlatformAds.Service.ShowRewardedAsync("reward_daily");
if (shown.IsSuccess && shown.Value.Outcome == AdShowOutcome.Completed)
{
    var claim = await PlatformAds.ClaimRewardAsync(shown.Value);       // 서버 지급 결과 확인
}
var bought = await PlatformPurchase.Service.PurchaseAsync("gem_100");  // 주문 → 결제 → 디스크 저장 → 지급 → 구매 확정
if (bought.IsSuccess)
    await PlatformAchievements.Service.UnlockAsync("first_purchase");
await PlatformCloudSave.Service.SaveAsync("main", json);
```

카테고리마다 호출 순서와 결과 분기는 [카테고리 사용법](docs/platform-services/usage/README.md)에 흐름도로 정리했습니다. 계정, 광고 보상, 결제는 게임 서버 API를 연결해야 동작합니다(`IAuthBackend`, `IAdRewardBackend`, `IPurchaseBackend`). 붙이는 동안에는 `com.frenil.platform-services.testing`의 가짜 서버로 확인합니다. 설치부터 실행까지는 [공통 패키지 README](Packages/com.frenil.platform-services/README.md)와 [빈 프로젝트에 적용하기](docs/platform-services/quickstart-check.md)에, 제공사별 SDK 연결은 각 패키지의 `Documentation~/providers`에 있습니다.

## 설계에서 정한 것

- **카테고리 = 패키지, 제공사 = 어셈블리.** 제공사는 실행 시 등록으로 연결되고 프로필이 고릅니다. 새 제공사는 폴더 하나(asmdef, 어댑터, 매뉴얼)입니다.
- **지급은 서버가 확인한 뒤에만.** 광고 보상은 시청 ID, 결제는 거래 ID로 한 번만 지급합니다. 요청을 먼저 디스크에 남겨, 앱이 죽어도 다음 로그인 때 스스로 다시 보냅니다.
- **여러 제공사의 규칙을 카테고리가 정합니다.** 광고는 1순위가 실패하면 같은 요청에서 2순위로, 분석은 모두에 동시에 보내고 한 곳이 실패해도 나머지는 계속합니다.
- **결과를 공통 이벤트로 내보냅니다.** 로그인, 광고 보상, 구매, 업적, 다운로드 결과를 각 카테고리가 내보내고 분석이 게임의 이벤트 정의에 있는 것만 기록합니다. 카테고리끼리는 참조하지 않습니다.
- **멈춘 시간은 시간 제한에서 뺍니다.** 광고, 결제 창, Steam 오버레이로 앱이 멈춘 동안은 타임아웃이 흐르지 않습니다.

## 검증 결과

| 무엇 | 결과 | 조건 |
|---|---|---|
| EditMode | 311개 통과 | 개발 프로젝트 |
| PlayMode | 18개 통과 | 광고 타이밍, 로비 장애 주입과 미리보기, Steam(실제 클라이언트, 앱 480) |
| 카테고리 조합 컴파일 | 9개 통과 | 빈 프로젝트에 카테고리 하나씩, 리소스 + Addressables, 전체 |
| 빈 프로젝트 적용 | 통과 | Git 주소 설치, 여섯 카테고리, 테스트 씬 샘플 가져오기 |
| AdMob, Yandex | 테스트 광고 표시, 양방향 우선순위 대체 | BlueStacks |
| Firebase (Android) | 익명 로그인(다시 켜도 같은 uid), 이벤트 업로드. AdMob·Yandex·Unity IAP와 Gradle 충돌 없음 | BlueStacks, SDK 14.2.0 |
| Firebase JS (WebGL) | 익명 로그인, 이벤트 전송 | 로컬 웹 서버 |
| Steam | 티켓 로그인, 업적, Steam Cloud(충돌 보호 포함), 오버레이 동안 시간 제한 멈춤 | Windows 빌드, 앱 480, Steam 클라이언트로 실행 |
| Unity IAP | 상품 조회, 소모품·비소모품 구매, 서버 지급 뒤 구매 확정 | 에디터 가짜 스토어 |
| 웹 결제 흉내 | 결제 페이지, 탭 복귀, 폴링, 지급과 확정 | WebGL 브라우저 |
| Lobby Flow 여정 | 일곱 카테고리를 한 흐름으로(게스트 → 광고 → 구매 → 업적 → 계정 연결과 전환 → 로그아웃) | PlayMode |

## 만들면서 찾아 고친 문제

| 증상 | 원인 | 해결 |
|---|---|---|
| WebGL 빌드에서 `local-file` 저장이 "미지원" | 프로필로만 고르는 제공사 어셈블리를 게임 코드가 참조하지 않아 IL2CPP 코드 제거가 통째로 뺌 | 제공사 어셈블리마다 `[assembly: AlwaysLinkAssembly]` |
| Windows 빌드 시작 때 "스크립트 없음" 오류 7개 | 설정 에셋이 모든 플랫폼 프로필을 참조해 Android SDK 설정 에셋이 빌드에 들어감 | 빌드 동안만 다른 플랫폼 칸을 비우는 빌드 처리기 |
| Firebase Android 초기화 실패(`Failed to read Firebase options`) | `google-services.json`에 Player Settings 기본 패키지 이름이 없으면 에디터 도구가 batchmode에서 경고 없이 설정을 만들지 않음 | 두 앱을 모두 등록한 파일 사용, 매뉴얼에 기록 |
| Android 로비 UI가 비고 번들 오류가 쏟아짐 | 같은 PC에 전체 빌드 결과 없이 콘텐츠 업데이트 빌드만 해서, 바뀌지 않은 로컬 번들이 만들어지지 않은 채 앱에 들어감 | 플레이어 빌드 전 검사가 카탈로그의 로컬 번들이 모두 있는지 확인 |
| 자동 로그인보다 늦게 초기화된 분석이 `login` 이벤트를 놓침 | 계정이 분석보다 먼저 초기화됨 | 공통 이벤트 대기열(분석 초기화 전 이벤트 보존) |
| Steam 티켓을 서버 키 없이 확인할 수 없음 | 앱 480에는 퍼블리셔 Web API 키가 없음 | 같은 클라이언트의 `BeginAuthSession`으로 확인하는 검증 서버 |

## 하지 않은 것

- **실결제와 실제 게임 서버는 없습니다.** Unity IAP 가짜 스토어, 웹 결제 흉내, 가짜 서버(`testing` 패키지)와 데모 서버로 흐름을 재현합니다.
- Steam은 Valve 테스트 앱(480)만 썼습니다. 출시와 업로드는 하지 않았습니다.
- 광고는 에뮬레이터(BlueStacks)까지 확인했습니다. 실제 휴대폰은 확인 전입니다.
- 광고 동의(UMP), 전면·배너 광고, iOS는 범위 밖입니다.
- 버전 태그(`v0.1.0`)는 아직 없습니다. 설치 주소는 `#main`을 씁니다.

## 저장소 구성

```text
Packages/
  com.frenil.platform-services            공통: 결과 타입, 제공사 등록, 프로필, 초기화, 설정 창
  com.frenil.platform-services.<카테고리>   auth, analytics, ads, purchase, cloudsave, achievements, content
  com.frenil.platform-services.testing    가짜 서버와 테스트 씬 샘플
  com.frenil.addressables-delivery        Addressables 빌드, CCD 업로드, 그룹 검사 (Lobby Flow)
Assets/
  LobbyFlow, LobbyFlowContent             데모 게임과 원격 콘텐츠
  PlatformServices                        이 저장소의 설정 에셋과 플랫폼별 프로필
ci/, Jenkinsfile                          테스트, 조합 컴파일, 빌드, 릴리스
```

## 문서

| 문서 | 내용 |
|---|---|
| [카테고리 사용법](docs/platform-services/usage/README.md) | 공통 초기화와 카테고리 7개의 호출 흐름도, 결과 처리 |
| [테스트 씬](docs/platform-services/test-scene.md) | 카테고리 창, 엣지케이스 시나리오, 실제 제공사로 빌드하기 |
| [Lobby Flow 플랫폼 기능](docs/lobby-flow/lobby-demo.md) | 게임 흐름, 화면별 카테고리, 데모 서버, 출시라면 바뀌는 것 |
| [Lobby Flow 콘텐츠 업데이트](docs/lobby-flow/content-update.md) | Addressables 겨울 v1 → 봄 v2, CCD 배포, 리소스 수명 계측 |
| [플랫폼 서비스 사양](docs/platform-services/SPEC.md), [Lobby Flow 사양](docs/lobby-flow/SPEC.md) | 동작 규칙, 결정과 진행 기록 |

Unity 6000.3.9f1, URP, Addressables 2.8.1, Steamworks.NET 2025.165.0, Firebase Unity SDK 14.2.0, Google Mobile Ads, Yandex Mobile Ads 8.6.0, Unity IAP 5.5.1, Jenkins. [MIT 라이선스](LICENSE)
