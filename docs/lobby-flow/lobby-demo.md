# Lobby Flow: 게임에 적용했을 때

[← README](../../README.md) · [테스트 씬](../platform-services/test-scene.md) · [Lobby Flow 콘텐츠 업데이트](content-update.md) · [카테고리 사용법](../platform-services/usage/README.md)

Lobby Flow는 플랫폼 서비스를 **실제 게임처럼 붙였을 때 어떻게 동작하는지** 보여 주는 데모 게임입니다. 테스트 씬이 카테고리를 하나씩 떼어 실패 상황을 재현한다면, 로비는 일곱 카테고리를 한 게임의 흐름 안에서 함께 씁니다. 플레이어는 로그인하고, 광고를 보고 보석을 받고, 상점에서 사고, 업적을 달성하고, 챕터 콘텐츠를 받아 들어갑니다.

게임 코드는 카테고리 인터페이스만 알고, 어떤 SDK 위에서 도는지는 빌드 대상의 프로필이 정합니다. Windows 개발 빌드는 fake 제공사로, Android 빌드는 AdMob > Yandex 광고, Unity IAP 결제, Addressables 리소스로 같은 코드가 돕니다.

<img src="media/platform-lobby.png" width="720" alt="Android 로비: 게스트 player-0001, AdMob 테스트 광고를 보고 보석 30, 남은 광고 4/5">

BlueStacks에서 실행한 Android 개발 빌드입니다. 시작 콘텐츠 15KB를 받고, 게스트로 들어가 AdMob 테스트 광고를 끝까지 본 뒤입니다. 데모 서버가 보석 30을 지급했고 남은 광고 횟수가 4/5로 줄었습니다.

| 로그인 화면 | 업적 |
|---|---|
| <img src="media/platform-login.png" width="420" alt="로그인 화면: 게스트로 시작, 데모 계정 A, 데모 계정 B"> | <img src="media/platform-achievements.png" width="420" alt="업적 창: 7개 중 광고 3번 보기 1/3 진행"> |

## 흐름

```text
Boot → 카탈로그 확인과 시작 콘텐츠 받기 (리소스) → 데이터 읽기
     → 수집 동의 (분석, 처음 한 번) → 플랫폼 서비스 초기화
     → 로그인 화면 (계정: 게스트 / 데모 계정 A / 데모 계정 B). 지난 로그인이 기억돼 있으면 자동 로그인
     → 진행 불러오기 (저장) → Lobby
Lobby 상단 바 → 계정 · 보석 · 광고 보상(하루 5번) · 상점 · 업적 · 설정
Lobby 본문   → 캐릭터 상세 · 코스튬 · 챕터 선택 → 챕터 콘텐츠 받기 (리소스) → 던전 클리어 (보상)
```

## 화면과 카테고리

| 화면 | 쓰는 카테고리 | 플레이어가 겪는 것 |
|---|---|---|
| 로그인 화면 `TitlePopup` | 계정 | 게스트(창 없는 익명 로그인) 또는 데모 계정(로그인 창 흉내). 정지 계정, 서버 연결 실패 안내 |
| 계정 창 `AccountPopup` | 계정, 저장, 업적 | 게스트 진행을 데모 계정에 연결(사용자 ID 그대로), 다른 계정으로 전환(그 계정의 보석, 진행, 업적), 로그아웃 |
| 광고 버튼 | 광고 | 우선순위 대체로 광고 표시, 끝까지 봐야 보상 30. 서버가 하루 5번까지 지급. 광고 제거를 샀으면 광고 없이 바로 보상 |
| 상점 `ShopPopup` | 결제 | 보석 100개(소모품), 스타터 팩(계정당 1회), 광고 제거(비소모품), 구매 복원. "확인 중"이면 다음 접속 때 자동 지급 |
| 업적 `AchievementsPopup` | 업적 | 7개(첫 구매, 광고 3번, 첫 챕터, 챕터 3곳, 캐릭터 3명, 코스튬, 첫 클리어)의 진행도와 플랫폼 반영 대기 |
| 설정 `SettingsPopup` | 분석, 저장 | 수집 동의 바꾸기, 저장 상태와 지금 동기화. 개발 빌드에서는 개발자 메뉴(아래) |
| 로비, 챕터 | 리소스, 분석 | 시작 패치, 챕터 들어갈 때 받기, 화면 단위 리소스 소유. `chapter_entered` 기록 |
| 던전 `DungeonClearBar` | 분석, 업적 | 클리어 보상 20(서버 지급), `stage_cleared` 기록, 첫 클리어 업적 |

로그인, 광고 보상, 구매, 업적 달성, 콘텐츠 다운로드는 게임 코드가 분석 이벤트를 따로 보내지 않습니다. 각 카테고리가 공통 이벤트 통로로 결과를 내보내고, 분석 카테고리가 게임의 이벤트 정의(`LobbyAnalyticsSchema`)에 있는 것만 기록합니다.

### 개발자 메뉴

개발 빌드의 설정 창에서 테스트 씬의 시나리오 일부를 게임 안에서 만들 수 있습니다.

- 서버 끊기, 다음 지급 응답 없음(구매나 광고 보상을 "확인 중"으로 만들고 다음 접속 때 자동 지급 확인)
- 다른 기기 저장 흉내, 같은 버전 저장 충돌(어느 쪽을 쓸지 묻는 팝업)
- 최근 분석 기록(제공사별 전송 결과)

## 게임 코드가 하는 일

플랫폼 서비스를 붙이는 코드는 `Assets/LobbyFlow/Runtime/Platform`에 모여 있습니다.

| 파일 | 하는 일 |
|---|---|
| [GamePlatform.cs](../../Assets/LobbyFlow/Runtime/Platform/GamePlatform.cs) | 조립 지점. 서버 연결, 이벤트 정의, 초기화, 로그인·연결·전환·로그아웃, 수집 동의, 클리어 |
| [DemoServer.cs](../../Assets/LobbyFlow/Runtime/Platform/DemoServer.cs) | 게임 서버 대신. 계정 검증과 연결, 광고 보상(시청 ID당 한 번, 하루 5번), 주문과 지급(거래 ID당 한 번, 상품 규칙), 클리어 보상. 기록을 `persistentDataPath/lobbyflow/demo-server.json`에 남김 |
| [GemWallet.cs](../../Assets/LobbyFlow/Runtime/Platform/GemWallet.cs) | 보석 표시. 잔액은 서버가 갖고 클라이언트는 서버 값을 보여 주기만 함 |
| [GameProgress.cs](../../Assets/LobbyFlow/Runtime/Platform/GameProgress.cs) | 진행 저장(선택, 살펴본 캐릭터, 들어간 챕터), 업적 정의와 기록, 저장 충돌 질문 |

초기화 전에 서버와 정의를 연결하고 한 번 초기화합니다.

```csharp
PlatformAuth.Configure(server, autoSignIn: remembered);   // 토큰 검증, 게임 사용자 ID
PlatformAds.ConfigureRewards(server);                       // 시청 ID로 한 번만 보상
PlatformPurchase.Configure(server);                         // 주문, 영수증 확인, 거래 ID로 한 번만 지급
PlatformAnalytics.Configure(Resources.Load<AnalyticsSchemaAsset>("LobbyAnalyticsSchema"));
GameProgress.Configure();                                   // 저장 형식, 업적 정의

await PlatformServices.InitializeAsync();   // 계정 → 자동 로그인 → 나머지. 지난 실행의 미지급 구매와 광고 보상은 여기서 다시 보냄
```

화면 코드는 서비스를 그대로 씁니다. 광고 버튼은 `ShowRewardedAsync` 뒤 `PlatformAds.ClaimRewardAsync`로 서버 지급을 받고, 상점은 `PlatformPurchase.Service.PurchaseAsync`를 부릅니다.

## 실제 출시라면 바뀌는 것

| 지금 | 실제 게임 |
|---|---|
| `DemoServer`(클라이언트 안, 파일 기록) | 게임 서버 API. `IAuthBackend`, `IAdRewardBackend`, `IPurchaseBackend` 세 인터페이스만 맞추면 게임 코드는 그대로 |
| 계정 fake(데모 계정 A/B) | 프로필에서 Firebase, Steam 등으로 교체. 로그인 화면의 데모 계정 선택은 가짜 SDK 전용이라 함께 바꿈 |
| Android 광고는 AdMob·Yandex 테스트 광고 단위 | 실제 광고 단위 ID와 광고 동의(UMP) |
| Unity IAP 가짜 스토어 | Google Play 상품과 서버 영수증 검증 |

## 확인한 결과

| 확인 | 결과 |
|---|---|
| 로비 여정 PlayMode (2026-11-24) | 처음 실행 → 수집 동의 → 게스트 → 광고 +30 → 보석·스타터 팩·광고 제거 구매 → 광고 없이 보상 → 지급 응답 없음으로 확인 중 → 데모 계정 A 연결(확인 중이던 보상 자동 지급) → B 전환 → A 복귀 → 업적 7개 → 동의 철회 → 다른 기기 저장 → 클리어 → 로그아웃 → 다시 로그인 |
| 리소스 카테고리로 옮긴 뒤 여정 (2026-11-25) | 일곱 카테고리 초기화, 게스트, 광고 보상, 구매 3종, 광고 없이 보상, 클리어와 업적 3개, 동기화, 리소스 확인, 분석 기록, A 연결(사용자 ID 그대로) → B 전환 → A 복귀(보석 그대로) → 로그아웃 |
| 그 과정에서 걸린 규칙 | 1초 안 재구매 막기, 이미 진행이 있는 계정에 연결 막기(`ACCOUNT_IN_USE`), 스타터 팩 1회(`SOLD_OUT`) |
| Android 빌드 (2026-11-25, BlueStacks) | 시작 콘텐츠 15KB 받기 → 수집 동의 → 게스트 → AdMob 테스트 광고 → 서버 지급 보석 30, 광고 업적 1/3. BlueStacks에는 Play 결제가 없어 Unity IAP 초기화가 시간 초과로 끝나고, 상점은 구매 버튼을 끄고 그 이유를 알립니다 |
| 그 과정에서 고친 것 | 업데이트 빌드만 한 PC에서 앱에 로컬 번들이 빠져 로비 UI가 비던 문제 → 플레이어 빌드 전 검사가 카탈로그의 로컬 번들이 모두 있는지 확인. 스토어 연결 실패 때 상점이 이유 없이 버튼만 끄던 문제 → 안내 추가 |

콘텐츠 업데이트(겨울 v1 → 봄 v2), CCD 배포, 리소스 수명 계측은 [콘텐츠 업데이트](content-update.md)에 있습니다.

## 한계

- 계정은 가짜 SDK의 데모 계정을 전제로 합니다. 로비를 Steam이나 Firebase 계정 프로필로 돌리면 로그인 화면의 데모 계정 선택이 맞지 않습니다. 실제 SDK 계정은 테스트 씬에서 확인했습니다.
- 실제 결제와 실제 게임 서버는 없습니다. 서버 규칙은 `DemoServer`가 흉내 냅니다.
