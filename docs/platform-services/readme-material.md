# README 자료 (플랫폼 서비스)

루트 README를 다시 쓸 때 가져다 쓸 내용이다. 2026-11-24에 저장소 밖 빈 프로젝트에서 패키지를 처음부터 붙여 보며 정리했다. 수치와 로그는 모두 그날 실제로 나온 값이다.

---

## 1. 한 줄 소개 (후보)

- 계정, 분석, 광고, 결제, 저장, 업적, 리소스(Addressables)를 **카테고리 패키지**로 나누고, 카테고리 안에서 AdMob, Yandex, Unity IAP, Steam, Firebase 같은 **제공사를 골라 끼우는** Unity UPM 패키지 묶음.
- 게임 코드는 `IAdService`, `IPurchaseService` 같은 인터페이스만 알고, 어떤 SDK와 플랫폼 위에서 도는지는 프로필 에셋이 정한다.
- 실패 상황(응답 유실, 콜백 누락, 지급 전 앱 종료, 결과를 돌려주지 않는 웹 결제, 한 제공사만 실패)을 가짜 제공사로 골라 재현하고 테스트로 고정했다.

## 2. 구성 표

| 카테고리 | 인터페이스 | 제공사 (상태) | 여러 제공사 규칙 |
|---|---|---|---|
| 계정 | `IAuthService` | fake, Steam(앱 480 검증), Firebase Android·웹(어댑터, 미검증) | 하나만 |
| 분석 | `IAnalyticsService` | fake, local-log, Firebase Android·웹(어댑터, 미검증) | 모두에 동시 전송 |
| 광고(보상형) | `IAdService` | fake, AdMob·Yandex(BlueStacks 검증) | 우선순위 대체 |
| 결제 | `IPurchaseService` | fake, Unity IAP(에디터 가짜 스토어 검증), web-sim(WebGL 브라우저 검증) | 하나만 |
| 저장 | `ICloudSaveService` | fake, local-file, Steam Cloud(앱 480 검증) | 하나만 |
| 업적 | `IAchievementService` | fake, Steam(앱 480 검증) | 하나만 |
| 리소스 | `IContentService` | Addressables(로비 데모, Windows/Android/CCD 검증), fake(패치 시나리오, 기본은 실제 통과) | 하나만 |

플랫폼별 프로필 예: Windows = Steam 계정·업적·Steam Cloud, Android = AdMob > Yandex·Unity IAP·local-file, WebGL = web-sim·local-file·local-log.

## 3. 빠른 시작 (빈 프로젝트에서 검증함)

### 3-1. 설치

`Packages/manifest.json`에 공통 패키지와 쓸 카테고리를 적는다. UPM은 패키지 의존성에 Git URL을 적을 수 없어 **공통 패키지 줄을 항상 함께** 적는다. 개발 중에는 가짜 서버가 든 `testing`도 넣는다.

```json
"com.frenil.platform-services":              "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#v0.1.0",
"com.frenil.platform-services.auth":         "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.auth#v0.1.0",
"com.frenil.platform-services.analytics":    "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.analytics#v0.1.0",
"com.frenil.platform-services.ads":          "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.ads#v0.1.0",
"com.frenil.platform-services.purchase":     "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.purchase#v0.1.0",
"com.frenil.platform-services.cloudsave":    "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.cloudsave#v0.1.0",
"com.frenil.platform-services.achievements": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.achievements#v0.1.0",
"com.frenil.platform-services.testing":      "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.testing#v0.1.0"
```

> 검증 때는 푸시 전이라 같은 커밋을 `git+file:///…#<커밋>`으로 설치했다. 태그 `v0.1.0`은 아직 없다.

### 3-2. 프로필과 설정 (에셋 두 개)

1. **Create ▸ Frenil ▸ Platform Services ▸ Profile**: 카테고리마다 제공사 ID를 우선순위 순서로 적는다.
2. **Create ▸ Frenil ▸ Platform Services ▸ Config**를 아무 `Resources/` 폴더에 `PlatformServicesConfig` 이름으로 두고 빌드 대상별 프로필을 연결한다.

검증에 쓴 프로필: 계정 `fake`, 분석 `local-log`, 광고 `fake`, 결제 `fake`, 저장 `local-file`, 업적 `fake`. 가짜 광고는 설정 에셋 없이도 동작했다.

### 3-3. 코드 (README에 그대로 실을 수 있는 최소 예)

```csharp
// 초기화 전에: 서버 연결, 분석 스키마, 저장 형식, 업적 정의
PlatformAuth.Configure(myAuthBackend);
PlatformAds.ConfigureRewards(myRewardBackend);
PlatformPurchase.Configure(myPurchaseBackend);
PlatformAnalytics.Configure(new AnalyticsSchema().AddPlatformEvents()
    .Define("stage_cleared", new ParamDefinition("stage", ParamType.Int, required: true)));
PlatformCloudSave.Configure(new SaveFormat(1));
PlatformAchievements.Configure(new[] { new AchievementDefinition("first_purchase") });

await PlatformServices.InitializeAsync();          // 계정 → 자동 로그인 → 나머지 카테고리

var shown = await PlatformAds.Service.ShowRewardedAsync("reward_daily");
var claim = await PlatformAds.ClaimRewardAsync(shown.Value);          // 서버가 지급을 확인한 뒤에만 보상
var bought = await PlatformPurchase.Service.PurchaseAsync("gem_100");  // 주문 → 결제 → 디스크 저장 → 지급 → 구매 확정
await PlatformAchievements.Service.UnlockAsync("first_purchase");
PlatformAnalytics.Service.Track("stage_cleared", new Dictionary<string, object> { { "stage", 3 } });
await PlatformCloudSave.Service.SaveAsync("main", json);
```

### 3-4. 실행 결과 (빈 프로젝트, PlayMode, 2026-11-24)

```
초기화: Success, 프로필 GameProfile
계정: player-0001 (fake:anon-001-3c0c16, anonymous)
광고 표시: Completed
광고 보상: 지급 확인
구매: gem_100 지급
업적: first_purchase 달성
분석: stage_cleared: local-log: Sent stage_cleared
저장: 성공, 불러오기: {"gems":100}
```

`local-log` 파일에는 게임이 직접 보낸 `stage_cleared` 말고도 `login`, `ad_reward_granted`, `purchase_completed`, `achievement_unlocked`가 **따로 코드 없이** 기록됐다(공통 이벤트 통로). 경고 로그는 없었다.

### 3-5. 테스트 씬 (testing 패키지 샘플)

UISystem을 설치하고 Package Manager ▸ `Frenil Platform Services - Testing` ▸ **Samples** ▸ `Platform Services Test` ▸ **Import**. 가져온 씬을 열고 Play하면 샘플 프로필(fake 제공사)로 초기화하고 여섯 카테고리 테스트 창이 열린다(빈 프로젝트 PlayMode로 확인, 오류와 경고 없음).

## 4. 설계 포인트 (README 본문 후보)

- **카테고리 = 패키지, 제공사 = 어셈블리.** 제공사 asmdef는 SDK 패키지가 있을 때만 `versionDefines` 심볼로 컴파일된다. SDK를 빼면 그 제공사만 조용히 빠지고, 프로필에 남은 제공사는 경고 뒤 건너뛴다.
- **게임 코드는 제공사를 모른다.** 제공사는 실행 시 등록(`ProviderRegistry`)으로 연결되고 프로필이 고른다. 새 제공사 = 폴더 하나(asmdef, 어댑터, 매뉴얼).
- **"지급은 서버가 확인한 뒤에만."** 광고 보상은 시청 ID, 결제는 거래 ID로 한 번만 지급하고, 요청을 먼저 디스크에 저장해 앱이 죽어도 다음 로그인 때 스스로 다시 보낸다.
- **실패를 재현할 수 있게.** 모든 카테고리에 fake 제공사와 가짜 서버가 있고, 테스트 씬에서 엣지케이스 시나리오를 골라 적용한다(광고 20, 결제 18, 계정 15, 분석 12, 저장 11, 업적 8, 리소스 9).
- **멈춘 시간은 시간 제한에서 뺀다.** 광고, 결제 창, Steam 오버레이로 앱이 멈춘 동안은 타임아웃이 흐르지 않는다(`AppLifecycle`).

## 5. 검증 수치

| 무엇 | 결과 | 조건 |
|---|---|---|
| EditMode | 296개 통과 | 개발 프로젝트, Windows 대상 |
| Steam PlayMode | 4개 통과 | 실제 Steam 클라이언트, 앱 480 |
| 카테고리 조합 컴파일 | 9개 통과 | 빈 프로젝트에 카테고리 하나씩, 리소스 + Addressables, 전체 (`ci/package-combos.ps1`) |
| 빈 프로젝트 빠른 시작 | 1개 통과 | 여섯 카테고리, Git 주소 설치 |
| WebGL 빌드 | 23.8MB, 브라우저에서 동작 | 개발 빌드 아님, gzip + 압축 풀기 대체 |
| 광고 실제 SDK | AdMob·Yandex 테스트 광고, 양방향 우선순위 대체 | BlueStacks |

## 6. 만들면서 찾아 고친 문제 (README "겪은 문제" 후보)

| 증상 | 원인 | 해결 |
|---|---|---|
| WebGL 빌드에서 `local-file` 저장이 "미지원" | 프로필로만 고르는 제공사 어셈블리를 게임 코드가 참조하지 않아 IL2CPP 코드 제거가 통째로 뺐다 | 제공사 어셈블리마다 `[assembly: AlwaysLinkAssembly]` |
| 빌드 대상을 WebGL로 바꾸면 Steam 코드 컴파일 오류 | Steamworks.NET이 WebGL에서 자기 코드를 끈다. asmdef의 Editor 포함만으로는 막지 못한다 | `defineConstraints`에 `UNITY_STANDALONE_WIN` |
| WebGL에서 한글이 안 보임 | WebGL에는 OS 글꼴 대체가 없다 | WebGL에서만 기본 글꼴을 나눔고딕으로 바꿈 |
| SDK 없는 게임 프로젝트에서 패키지 테스트 2개 실패 | 테스트가 개발 프로젝트에 SDK가 있다고 가정 | SDK가 없으면 건너뜀(빈 프로젝트 설치로 발견) |
| CI 스크립트가 Unity 종료 뒤에도 끝나지 않음 | PowerShell 5.1 `Start-Process -Wait`가 Unity가 남긴 자식 프로세스까지 기다린다 | Unity 본체만 기다리고 종료 코드 보존 |
| 빈 프로젝트가 manifest를 읽지 못함 | PowerShell 5.1 `-Encoding utf8`이 BOM을 붙인다 | BOM 없이 쓴다 |
| Steam 티켓을 서버 키 없이 확인 | 앱 480에는 퍼블리셔 Web API 키가 없다 | 같은 클라이언트의 `BeginAuthSession`으로 확인하는 `SteamTicketCheckBackend` |

## 7. 하지 않은 것과 한계 (README에 꼭 적을 것)

- **실결제 없음.** Unity IAP 가짜 스토어, 웹 결제 흉내, 가짜 서버로 흐름만 재현한다.
- **실제 게임 서버 없음.** `testing` 패키지의 가짜 서버가 지급, 검증, 중복 방지를 흉내 낸다.
- Steam은 Valve 테스트 앱 480만. 출시와 SteamPipe 업로드는 하지 않았다. 실제 오버레이는 아직 확인 전.
- Firebase(Android, 웹)는 어댑터와 매뉴얼까지. 프로젝트를 연결한 동작 확인은 아직이다.
- 광고 동의(UMP), 전면·배너 광고, iOS는 범위 밖.
- 광고는 에뮬레이터(BlueStacks)까지 확인했다. 실제 휴대폰은 아직.

## 8. 빠른 시작에서 느낀 불편과 해소 (2026-11-25)

| 불편 | 원인 | 해소 |
|---|---|---|
| 게임 asmdef 참조가 많다(카테고리마다 둘, 공통 둘) | asmdef 참조는 이어지지 않아 게임 코드가 쓰는 타입의 어셈블리를 모두 적어야 한다 | asmdef 없이 쓰면 필요 없음(자동 참조)을 README에 적었다. asmdef를 쓰면 설정 창 **게임 어셈블리 참조**가 고른 카테고리 것만 넣는다(빈 프로젝트에서 8개 넣고 컴파일 확인) |
| 처음 붙이면 로그인, 광고 보상, 결제가 `NotSupported` | 세 카테고리는 게임 서버 연결이 필요하다. 가짜 서버 패키지 문제가 아니다 | 공통 README에 "게임이 연결할 서버" 표. `testing`은 적용 확인용(선택)으로 따로 소개 |
| 결제 예제의 `SetPlayerId` | 계정 패키지를 쓰면 로그인이 채운다 | 예제에 "계정 패키지가 없을 때만" 주석 |
| 프로필에 제공사를 손으로 적었다 | 설정 창에서 다 고를 수 있었다. fake는 카테고리 화면 "테스트용" 절에 있는데 시나리오 문서가 잘못 적었다 | 시나리오 문서와 공통 README "사용"을 설정 창 순서로 바꿈 |
## 9. 화면 후보

- WebGL 테스트 앱 첫 화면(카테고리 여섯 개 상태, 한글)과 웹 결제 완료 화면.
- 테스트 씬 엣지케이스 목록(광고 또는 결제 창).
- 설정 창(플랫폼 ▸ 카테고리 ▸ 제공사 세 단계).
- `local-log` 파일 한 줄(JSON Lines)과 Steam 업적 달성 알림.

검증용 빈 프로젝트는 `E:\Git\Potpolio_Repos\platform-services-quickstart`(저장소 밖)에 있다. 게임 코드는 `Assets/Game/QuickstartGame.cs`, 확인은 `Assets/Tests/QuickstartTests.cs`.
