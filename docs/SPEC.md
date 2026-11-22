# unity-platform-services SPEC (초안)

작성일: 2026-11-22. 상태: 초안, 구현 전.

이 문서는 로그인, 분석, 광고, 결제, 저장 SDK를 공통 인터페이스 뒤에 두고 Android, Steam(Windows), WebGL 세 플랫폼에 어댑터로 붙이는 UPM 패키지 묶음의 범위, 구조, 동작 규칙, 배포 방식을 정의한다. 최종 산출물은 게임 프로젝트가 Git URL로 설치하는 UPM 패키지와, 그 패키지를 버전으로 고정해 쓰는 샘플 게임이다.

`[확인]` 표시는 구현 첫 단계에서 실제로 확인한 뒤 이 문서를 고친다. 확인 결과가 다르면 범위를 줄이고, 줄인 사실을 README에 적는다.

---

## 1. 목표

- 게임 코드는 `IAuthService`, `IAnalyticsService`, `IAdService`, `IPurchaseService`, `ICloudSaveService`만 알고, 어떤 SDK와 플랫폼 위에서 도는지는 모른다.
- 같은 샘플 게임을 Android, Steam(Windows), WebGL로 빌드하고, 플랫폼마다 다른 SDK 어댑터가 붙는다.
- 플랫폼이 지원하지 않는 기능은 `#if`가 아니라 `IsSupported`로 묻는다. 새 플랫폼은 어댑터 패키지 하나를 더하는 것으로 끝나야 한다.
- 실패 상황(응답 지연, 콜백 누락, 지급 전 앱 종료, 결과를 돌려주지 않는 웹 결제)을 가짜 구현으로 골라 재현하고, 테스트로 고정한다.
- 패키지는 버전 태그로 배포하고, 샘플 프로젝트가 태그로 고정해 설치한다. 버전을 올려 개선점을 받는 과정까지 확인한다.
- Jenkins에서 테스트를 통과해야 세 플랫폼 빌드와 릴리스 태그가 나간다. WebGL 빌드는 웹에 올려 누구나 열어 볼 수 있게 한다.

### 1.1 하지 않는 것

| 항목 | 이유와 대신 하는 것 |
|---|---|
| Nintendo Switch 등 콘솔 | 개발자 계약과 개발 기기가 없다. 만들지 않았다고 README에 적고, 어댑터 구조로 확장 방법만 설명한다 |
| 실제 결제 | 스토어 등록과 퍼블리셔 키가 없다. Unity IAP 테스트 스토어, 가짜 서버로 흐름만 재현한다. README 첫 부분에 "실결제 없음"을 적는다 |
| 실제 게임 서버 | 프로세스 안에서 도는 가짜 서버(`FakeBackend`)가 지급, 검증, 중복 방지를 흉내 낸다. 서버 구현 경험으로 말하지 않는다 |
| Steam 출시와 SteamPipe 업로드 | Valve 테스트 앱(AppID 480)만 쓴다. 자기 앱이 없어 업로드는 하지 않는다 |
| iOS | 기본 범위 밖. Mac과 Xcode로 여유가 있을 때 선택 단계로 한다 `[확인: 진행 여부]` |
| 광고 수익화, 미디에이션 | AdMob 테스트 광고 ID로 보상형 광고 하나만 다룬다 |

---

## 2. 공고 요건과의 연결 (README에는 넣지 않음)

| 공고 | 이 프로젝트에서 보여 줄 것 |
|---|---|
| 결제, 광고, 로그인 외부 SDK 연동 (Firebase, Adjust) | Firebase Auth와 Analytics, Adjust, AdMob, Unity IAP, Steamworks 어댑터. 이벤트 이름을 SDK별로 바꿔 보내는 매핑 |
| Steam, WebGL 등 모바일 외 플랫폼 | Steam(480) 로그인과 업적, 오버레이 처리, WebGL에서 JS SDK 연결과 웹 결제 흉내 |
| 사내 공용 프레임워크 제작과 유지보수 | 코어 패키지와 어댑터 패키지 분리, 버전 규칙, CHANGELOG, 샘플 프로젝트의 버전 업그레이드 |
| 멀티플랫폼 빌드 지원 | 한 Jenkins 파이프라인에서 Android, Windows, WebGL 빌드. Gradle 의존성 정리 기록 |
| Git UPM, Webhook, Jenkins | Git URL과 태그 설치, 푸시 트리거와 빌드 결과 알림 |
| AI 도구 활용 사례 | `docs/AI.md`에 작업마다 직접 정한 것, 맡긴 것, 확인한 것을 남긴다 (11장) |

실무 경력과 섞지 않는다. 실무 SDK 연동은 모바일(Gamebase, GPGS, Firebase, AdMob, 감마니아 웹 결제)이고, 이 프로젝트는 그 경험을 모바일 외 플랫폼과 공용 패키지 형태로 옮겨 본 개인 작업이다.

---

## 3. 환경

| 항목 | 값 |
|---|---|
| Unity | 6000.3.9f1 (Lobby Flow와 같은 버전) |
| 직렬화 | Force Text, Visible Meta Files |
| 비동기 | Unity 6 `Awaitable`. UniTask 의존성을 넣지 않는다(설치하는 게임팀에 추가 의존을 강요하지 않기 위해). 순수 로직 계층은 비동기를 쓰지 않는다(5.6) |
| UI(샘플만) | `com.frenil.uisystem` (Git URL). 패키지 자체는 UI에 의존하지 않는다 |
| 빌드 대상 | Android, Windows(Steam), WebGL. iOS는 선택 |
| CI | 개발 PC의 Jenkins (Lobby Flow와 같은 환경) |
| WebGL 호스팅 | GitHub Pages `[확인: 압축 형식과 헤더. Brotli 헤더를 못 주면 Gzip이나 압축 해제 대체 사용]` |

### 3.1 외부 SDK와 설치 경로

| SDK | 쓰는 곳 | 설치 경로 | 계정과 키 |
|---|---|---|---|
| Firebase Unity SDK (Auth, Analytics) | Android | Google 제공 .tgz를 manifest에 등록 `[확인: 최신 버전과 Unity 6 지원]` | 무료 Firebase 프로젝트. `google-services.json`은 커밋하지 않는다 |
| Firebase JS SDK (Auth, Analytics) | WebGL | jslib에서 CDN 모듈을 불러온다. Unity SDK는 WebGL을 지원하지 않는다 `[확인]` | 같은 Firebase 프로젝트의 웹 앱 설정. 웹 설정값은 공개돼도 되는 값이지만 저장소에는 예시 파일만 둔다 |
| Adjust Unity SDK | Android | Git URL UPM `[확인: 공식 UPM 경로와 v5 API]` | Adjust 계정과 앱 토큰, sandbox 환경 `[확인: 개인이 무료로 받을 수 있는지. 안 되면 Adjust 어댑터는 컴파일과 매핑 테스트까지만]` |
| Google Mobile Ads (AdMob) | Android | OpenUPM 또는 .unitypackage `[확인]` | 계정 없이 Google 공개 테스트 앱 ID와 테스트 광고 단위 ID 사용 |
| Unity IAP (`com.unity.purchasing`) | Android, 에디터 | Unity 레지스트리 `[확인: 5.x API]` | Play Console 없이 에디터 테스트 스토어. 실기기 실결제 테스트는 하지 않는다 |
| Steamworks.NET | Windows | Git URL UPM `[확인: 태그]` | 계정 없이 AppID 480. `steam_appid.txt`를 빌드 폴더에 둔다. Steam 클라이언트 실행과 로그인 필요 |
| External Dependency Manager | Android | Firebase, AdMob이 함께 가져온다 | 없음 |

---

## 4. 패키지 구성

### 4.1 분할 기준

게임팀은 필요한 어댑터만 설치한다. 코어는 외부 SDK를 하나도 참조하지 않는다. 어댑터 하나를 설치하지 않아도 나머지는 컴파일된다.

| 패키지 | 내용 | 외부 의존 |
|---|---|---|
| `com.frenil.platform-services` | 서비스 인터페이스, 결과와 오류 타입, 설치 진입점, 미지급 대기열, 폴링 정책, 이벤트 매핑 표, 수명 처리 | 없음 |
| `com.frenil.platform-services.testing` | 가짜 구현 전부, `FakeBackend`, 시나리오 주입, 디버그 패널 | 코어 |
| `com.frenil.platform-services.firebase` | Firebase Auth와 Analytics 어댑터 (Android) | 코어, Firebase Unity SDK |
| `com.frenil.platform-services.firebase-web` | jslib와 Firebase JS SDK 어댑터, WebGL 저장 동기화 | 코어 |
| `com.frenil.platform-services.adjust` | Adjust 어댑터, 이벤트 토큰 매핑 | 코어, Adjust SDK |
| `com.frenil.platform-services.admob` | 보상형 광고 어댑터 | 코어, Google Mobile Ads |
| `com.frenil.platform-services.unity-iap` | Unity IAP 결제 어댑터 | 코어, Unity IAP |
| `com.frenil.platform-services.steam` | Steam 로그인, 업적, 오버레이, Cloud, 결제 흐름 흉내 | 코어, Steamworks.NET |

- 레지스트리에 없는 SDK(.tgz, .unitypackage로 들어오는 것)는 `package.json`의 `dependencies`에 적을 수 없다. 어댑터 README에 "설치 전제"로 적고, asmdef의 `versionDefines`와 `defineConstraints`로 SDK가 없으면 어댑터 어셈블리가 컴파일되지 않게 한다. 이 방식이 .tgz 설치 SDK에도 동작하는지 첫 단계에서 확인한다 `[확인]`.
- 어댑터 패키지는 같은 저장소에 두고 버전을 함께 올린다(5장). 따로 올리는 이득보다 호환 조합을 관리하는 비용이 크다고 본다.

### 4.2 저장소 구조

```
unity-platform-services/
├─ Packages/
│  ├─ com.frenil.platform-services/
│  │  ├─ package.json, README.md, CHANGELOG.md, LICENSE.md
│  │  ├─ Runtime/
│  │  │  ├─ Core/          순수 로직 (noEngineReferences: 대기열, 폴링 정책, 상태 머신, 매핑)
│  │  │  └─ Unity/         Awaitable 래퍼, 설치 진입점, 수명 처리, 메인 스레드 전달
│  │  ├─ Tests/
│  │  │  ├─ Editor/        EditMode
│  │  │  └─ Runtime/       PlayMode
│  │  └─ Samples~/QuickStart/
│  ├─ com.frenil.platform-services.testing/
│  ├─ com.frenil.platform-services.firebase/
│  ├─ com.frenil.platform-services.firebase-web/
│  ├─ com.frenil.platform-services.adjust/
│  ├─ com.frenil.platform-services.admob/
│  ├─ com.frenil.platform-services.unity-iap/
│  └─ com.frenil.platform-services.steam/
├─ Tests.Headless/         Core만 참조하는 .NET 테스트 프로젝트 (Unity 없이 실행)
├─ Sample/                 샘플 게임 Unity 프로젝트. 패키지를 Git URL과 태그로 설치
├─ ci/                     Jenkinsfile, 빌드 스크립트, 알림 스크립트
└─ docs/                   SPEC.md, AI.md, 플랫폼별 기록
```

- 개발 중에는 `Sample/Packages/manifest.json`이 `file:../../Packages/...`로 로컬 패키지를 참조한다. 릴리스 확인 단계에서만 Git URL과 태그로 바꿔 실제 설치 경로를 검증한다(5.3).
- 샘플 씬과 프리팹을 자동으로 만드는 빌더 에디터 코드는 커밋하지 않는다(.gitignore). 빌더가 만든 씬과 프리팹은 커밋한다. 커밋되는 문서에는 빌더를 적지 않는다.

---

## 5. 구조

### 5.1 서비스 인터페이스

모든 서비스가 공통으로 가진다.

| 멤버 | 의미 |
|---|---|
| `bool IsSupported` | 이 플랫폼에서 쓸 수 있는지. 미지원이면 게임 UI가 기능을 숨긴다 |
| `ServiceState State` | 초기화 전, 초기화 중, 준비됨, 실패 |
| `Awaitable<Result> InitializeAsync()` | 초기화. 여러 번 불러도 한 번만 실행된다 |

| 서비스 | 주요 동작 |
|---|---|
| `IAuthService` | 로그인, 로그아웃, 현재 사용자 ID, 서버 검증용 토큰 얻기, 로그인 상태 변경 이벤트 |
| `IAnalyticsService` | `Track(eventName, params)`, 사용자 속성, 수집 동의 상태 |
| `IAdService` | 보상형 광고 준비 여부, 불러오기, 표시. 결과는 완료, 중도 닫음, 실패로 나눈다 |
| `IPurchaseService` | 상품 목록, 구매, 미지급 복구, 구매 결과 이벤트 |
| `ICloudSaveService` | 슬롯 저장과 불러오기, 저장 시각과 버전 |

### 5.2 결과와 오류

예외를 던지지 않고 `Result` / `Result<T>`로 돌려준다. 오류는 게임 UI가 안내를 고를 수 있는 범주로 나눈다.

| 범주 | 예 | 게임 쪽 기본 안내 |
|---|---|---|
| `Cancelled` | 사용자가 결제나 로그인 창을 닫음 | 안내 없음 |
| `NotSupported` | 플랫폼 미지원 | 기능 숨김 |
| `NotReady` | 광고 미준비, 초기화 전 | 잠시 후 다시 |
| `Network` | 타임아웃, 오프라인 | 재시도 |
| `Sdk` | SDK가 돌려준 오류 코드 | 원문 코드를 로그에 남기고 일반 안내 |
| `Backend` | 서버 검증 실패, 한도 초과 | 서버가 준 사유별 안내 |
| `Pending` | 결제는 됐을 수 있으나 지급 확인 전 | "확인 중, 확인되면 지급" |

SDK 원문 오류 코드는 `Result`에 함께 담아 버리지 않는다. 게임팀이 문의를 받았을 때 원인을 찾을 수 있어야 한다.

### 5.3 설치와 선택

- 플랫폼별 `PlatformServicesProfile` ScriptableObject가 서비스마다 어떤 어댑터를 쓸지 정한다. 예: Android 프로필은 Auth에 Firebase, Analytics에 Firebase와 Adjust(여러 개 동시 전송), Ads에 AdMob, Purchase에 Unity IAP.
- 게임 코드는 `PlatformServices.Auth`처럼 진입점에서 꺼내 쓴다. 해당 서비스 어댑터가 없으면 `IsSupported == false`인 빈 구현이 들어간다(null을 돌려주지 않는다).
- 에디터와 개발 빌드는 프로필 대신 `testing` 패키지의 가짜 구현으로 바꿔 끼울 수 있다(디버그 패널에서 선택).
- 초기화 순서를 진입점이 정한다: 수집 동의 확인 → Auth → Analytics, Ads, Purchase(병렬) → Purchase의 미지급 복구. 게임 코드는 순서를 몰라도 된다.

### 5.4 스레드와 앱 수명

- SDK 콜백은 메인 스레드가 아닐 수 있다. 어댑터는 콜백을 받으면 메인 스레드로 넘긴 뒤 이벤트를 내보낸다. 게임 코드가 받는 모든 이벤트와 `Awaitable` 완료는 메인 스레드다.
- 앱 일시정지와 복귀(`OnApplicationPause`, `OnApplicationFocus`), Steam 오버레이 열림과 닫힘을 `ILifecycleSource` 하나로 모은다. 로그인 창, 광고, 결제 창 때문에 백그라운드로 갔다 오는 동안 진행 중인 요청을 실패로 판정하지 않는다.
- WebGL에는 스레드가 없다. `Task.Run`, 스레드 풀, 블로킹 대기를 쓰지 않는다.

### 5.5 이벤트 매핑

- 게임은 공통 이벤트 이름만 쓴다(`purchase_completed`, `ad_reward_granted`, `stage_cleared` 등). 이름과 파라미터는 `AnalyticsSchema` 에셋 하나에 정의한다.
- 어댑터별 매핑: Firebase는 이름 규칙(영문 소문자, 길이 제한)에 맞춘 이름, Adjust는 대시보드에서 발급한 이벤트 토큰. 매핑이 없는 이벤트는 그 어댑터로 보내지 않고 개발 빌드에서 경고한다.
- 스키마에 없는 이름을 `Track`에 넘기면 개발 빌드에서 오류 로그, 출시 빌드에서 무시한다. EditMode 테스트가 스키마와 매핑 표의 누락을 검사한다.

### 5.6 순수 로직 계층

미지급 대기열, 폴링 정책, 결제 상태 전이, 이벤트 매핑 검사는 `Runtime/Core`(엔진 참조 없음)에 둔다.

- 시간은 `IClock`으로 주입한다. 비동기를 쓰지 않고, 호출할 때마다 상태와 "다음에 할 일"을 돌려주는 상태 머신으로 만든다. 그래서 지연과 타임아웃 시나리오를 실제로 기다리지 않고 테스트한다.
- `Tests.Headless`에서 Unity 없이 실행한다. 이전 패키지(MVVM, Stat, RedDot)와 같은 방식이다.

---

## 6. 기능별 동작 규칙

### 6.1 로그인

| 플랫폼 | 어댑터 | 규칙 |
|---|---|---|
| Android | Firebase Auth (익명 로그인, Google 계정 연결은 선택) | 로그인 창이 떠서 앱이 백그라운드로 가도 요청을 유지한다 |
| Steam | Steamworks | Steam 클라이언트가 꺼져 있거나 로그인 안 됐으면 초기화 실패와 안내. 서버 검증용 인증 티켓을 얻어 `FakeBackend`에 넘긴다. 실제 Steam Web API 검증은 퍼블리셔 키가 없어 하지 않는다 |
| WebGL | Firebase JS (익명, Google 팝업은 선택) | 브라우저는 사용자 클릭 안에서 연 팝업만 허용한다. Unity 입력 처리는 그 문맥 밖이라 팝업이 막힐 수 있다. 버튼 클릭을 JS 쪽에서 받아 여는 방식을 시험한다 `[확인]` |

- 로그인 성공 뒤 서버 검증 단계를 반드시 거친다: SDK가 준 토큰 → `FakeBackend.VerifyLogin` → 게임 사용자 ID. 실무의 "SDK 확인 뒤 서버 검증" 구조와 같다.

### 6.2 분석과 어트리뷰션

- 수집 동의 전에는 어떤 SDK에도 이벤트를 보내지 않는다. 동의 전 이벤트는 버린다(보관했다 보내지 않는다).
- 한 번의 `Track`이 프로필에 등록된 모든 분석 어댑터로 간다. 어댑터 하나가 실패해도 다른 어댑터 전송은 계속한다.
- Steam은 데스크톱용 Firebase Analytics가 없다 `[확인]`. 로컬 파일 로그 어댑터로 대신하고, 이 사실을 README에 적는다.
- Adjust는 sandbox 환경에서만 보낸다. 출시 빌드 설정으로도 production을 쓰지 않는다.

### 6.3 보상형 광고

| 상황 | 기대 동작 |
|---|---|
| 광고 준비 전 버튼 | 버튼 비활성, 불러오기 진행 |
| 끝까지 시청 | `FakeBackend.GrantAdReward(광고상품ID, 시청ID)` 요청, 서버 성공 뒤에만 보상 표시 |
| 중간에 닫음 | 보상 없음, 안내 없음 |
| 표시 실패 | `Sdk` 오류, 다음 광고 불러오기 |
| 시청 완료 뒤 보상 요청 응답 없음 | 대기열에 남겨 재요청. 같은 시청ID는 서버가 한 번만 지급 |
| 광고 표시 중 앱 일시정지와 복귀 | 시청 결과를 그대로 처리 |
| Steam, WebGL | `IsSupported == false`, 샘플 UI에서 광고 버튼 숨김 |

- 광고 중에는 게임 오디오를 멈추고 시간 흐름(방치 보상 계산)은 유지한다.

### 6.4 결제

**공통 규칙** (실무 Gamebase 구조를 다시 구현하되, 실무에서 확인하지 못한 영속화를 추가)

- 스토어 결제 성공과 게임 지급은 다른 상태다. 결제 결과(영수증, 거래 ID)를 **디스크에 먼저 저장**한 뒤 지급을 요청한다. 서버가 지급을 확인한 건만 지운다.
- 지급 요청은 대기열에서 한 건씩. 응답이 없으면 자동 재시도 3회, 그래도 실패하면 유저가 재시도나 나중에 선택. 앱이 꺼져도 다음 초기화 때 디스크 대기열과 스토어 미소비 목록을 합쳐 같은 지급 경로로 넣는다.
- 복구는 정상 구매와 같은 경로를 탄다. 별도 분기를 만들지 않는다.
- 중복 지급 방지는 서버 책임이다. `FakeBackend`는 거래 ID로 한 번만 지급하고, 같은 요청이 다시 오면 "이미 지급됨"과 지급 내역을 돌려준다. 클라이언트는 이 응답을 성공으로 처리하고 대기열에서 지운다.
- 한정 상품: `FakeBackend`가 주문을 만드는 시점에 남은 수량을 검사한다. 클라이언트 버튼 막기는 보조 수단이다.
- 구매 버튼 재입력 제한 1초. 결제 중에는 입력만 막고 게임 시간은 흐른다.

**플랫폼별 흐름**

| 플랫폼 | 어댑터 | 흐름 |
|---|---|---|
| Android, 에디터 | Unity IAP | 스토어 결제 → 영수증 콜백 → 디스크 저장 → 지급 요청 → 확인 뒤 구매 확정(Confirm). 에디터는 테스트 스토어 |
| Steam | 결제 흐름 흉내 | 서버가 주문 생성 → 오버레이에 결제 승인 표시(흉내) → 승인 콜백 → 서버가 결제 확정 → 지급. 실제 Steam 결제 API는 퍼블리셔 키가 필요해 쓰지 않는다. 오버레이가 열린 동안 게임 입력 정지 처리는 실제 오버레이로 시험한다 |
| WebGL | 웹 결제 흉내 | 서버가 주문 생성 → 새 탭에 결제 페이지(정적 HTML) → **앱은 결과를 받지 못한다** → 서버에 주문 상태를 폴링 → 확인되면 지급하고 대기 해제 |

**WebGL 폴링 정책** (초기값, 구현하며 조정하고 기록한다)

- 2초 간격으로 시작해 1.5배씩 늘리되 최대 10초. 탭이 다시 활성화되면 즉시 한 번 조회.
- 최대 대기 120초. 넘으면 대기를 풀고 "결제 확인 중, 확인되면 지급된다"를 안내한다. 주문은 대기열에 남기고 다음 실행 때 다시 조회한다.
- 같은 결제 페이지를 여러 번 열어 한정 상품을 동시에 결제하는 경우를 시나리오로 재현하고, 서버 수량 검사로 막히는지 확인한다.

### 6.5 저장

| 플랫폼 | 저장소 | 규칙 |
|---|---|---|
| Android | 로컬 파일 | 클라우드 없음 (Firebase 저장소는 범위 밖) |
| Steam | Steam Cloud (Remote Storage) `[확인: AppID 480에서 쓸 수 있는지. 안 되면 로컬 파일과 충돌 규칙 테스트만]` | 로컬과 클라우드 중 저장 버전이 높은 쪽. 같은 버전에 내용이 다르면 유저에게 선택 |
| WebGL | `persistentDataPath`(IndexedDB) | 저장 뒤 브라우저 저장소 동기화가 필요한지 확인하고, 필요하면 jslib로 동기화 `[확인: Unity 6 기본 동작]` |

- 저장 파일에는 형식 버전을 넣는다. 이전 형식을 읽으면 변환하고, 미래 형식(더 높은 버전)은 읽지 않고 안내한다.
- 저장소 구현은 범위가 넘치면 가장 먼저 줄인다(9장).

---

## 7. 가짜 구현과 시나리오

`com.frenil.platform-services.testing`이 제공한다. 실제 어댑터와 같은 인터페이스를 구현한다.

### 7.1 FakeBackend

프로세스 안에서 도는 가짜 서버. 로그인 검증, 주문 생성, 결제 확정, 지급, 광고 보상 지급, 수량 관리를 한다. 상태는 디스크에 저장해 앱 재시작 시나리오를 재현한다.

- 거래 ID와 시청 ID로 중복 지급을 막는다(멱등).
- 응답 지연, 응답 유실(처리는 하고 응답만 안 줌), 처리 전 실패를 주입할 수 있다.

### 7.2 시나리오 주입

| 시나리오 | 주입 위치 |
|---|---|
| 응답 지연 n초 | FakeBackend, 가짜 SDK |
| 지급은 됐는데 응답 유실 | FakeBackend |
| SDK 콜백 누락 | 가짜 SDK |
| 결제 성공 직후 앱 종료 | 가짜 SDK와 디스크 대기열 (PlayMode에서 서비스 재생성으로 재현) |
| 결과를 돌려주지 않는 웹 결제 | 가짜 웹 결제 |
| 한정 상품 동시 결제 | FakeBackend |
| 광고 중도 닫음, 표시 실패 | 가짜 광고 |
| 로그인 중 앱 백그라운드 | 수명 이벤트 주입 |
| 오프라인 시작 | 네트워크 상태 주입 |

- 개발 빌드에는 디버그 패널을 넣어 시나리오를 고르고 실행 결과를 화면에 남긴다. 촬영과 시연에 쓴다.
- **모의 실패로 확인한 것과 실제 SDK, 실제 기기에서 확인한 것은 결과 기록에서 따로 적는다.** (Lobby Flow와 같은 원칙)

---

## 8. 검증 시나리오

| 상황 | 기대 동작 | 확인 방법 |
|---|---|---|
| 결제 성공 후 지급 응답 유실 | 재요청에 서버가 "이미 지급됨"으로 답하고 한 번만 지급된다 | Headless, PlayMode |
| 결제 성공 직후 앱 종료 | 재시작 뒤 초기화에서 같은 경로로 지급된다 | PlayMode |
| 자동 재시도 3회 실패 | 유저 선택 팝업. 재시도하면 횟수 초기화 | PlayMode |
| 웹 결제, 결과 미반환 | 폴링으로 확인 뒤 지급, 대기 해제 | Headless(시간 주입), WebGL 빌드 |
| 웹 결제, 120초 초과 | 안내 후 대기 해제, 다음 실행에 재조회로 지급 | Headless, WebGL 빌드 |
| 한정 상품 동시 결제 | 수량을 넘는 주문은 서버에서 거절 | Headless |
| 광고 시청 완료 후 보상 응답 유실 | 같은 시청 ID로 한 번만 지급 | Headless, PlayMode |
| 광고 미지원 플랫폼 | 버튼 숨김, 호출해도 `NotSupported` | PlayMode, 각 플랫폼 빌드 |
| 동의 전 분석 이벤트 | 어떤 어댑터로도 가지 않는다 | PlayMode |
| 스키마에 없는 이벤트 | 개발 빌드 오류 로그 | EditMode |
| SDK 콜백이 메인 스레드 밖에서 옴 | 게임 이벤트는 메인 스레드에서 받는다 | PlayMode (가짜 SDK가 다른 스레드에서 콜백) |
| Steam 클라이언트 꺼짐 | 초기화 실패 안내, 게임은 오프라인으로 계속 | Windows 빌드 실행 |
| Steam 오버레이 열림 | 게임 입력 정지, 닫히면 복귀 | Windows 빌드 실행 |
| WebGL 새로고침 후 저장 | 저장 내용 유지 | WebGL 빌드 |
| 어댑터 패키지 하나 제거 | 나머지가 컴파일되고 해당 서비스는 `IsSupported == false` | 샘플 프로젝트에서 패키지 제거 후 빌드 |
| 패키지 버전 올림 | 샘플이 태그를 바꿔 새 버전을 받고, CHANGELOG의 할 일대로 고쳐 빌드 | 5장 절차 |

---

## 9. 플랫폼별 빌드와 예상 이슈

기록할 거리가 생기는 곳이다. 겪은 것은 `docs/platform-notes.md`에 원인, 확인 방법, 해결로 남긴다.

**Android**
- Firebase, AdMob, Adjust가 같은 Android 라이브러리를 다른 버전으로 요구할 수 있다. External Dependency Manager로 해결하고, 해결 전후 Gradle 의존성 목록을 기록한다.
- `AndroidManifest` 병합 충돌, AdMob 앱 ID 메타데이터, 최소와 대상 SDK 버전, Custom Gradle 템플릿 사용 여부.
- 64비트(IL2CPP, ARM64), AAB 빌드.

**Steam (Windows)**
- `steam_appid.txt`(480)를 실행 파일 옆에 둔다. 빌드 후처리로 복사한다.
- `SteamAPI.Init` 실패 처리, 매 프레임 `SteamAPI.RunCallbacks`, 종료 시 `SteamAPI.Shutdown`.
- 오버레이 활성화 콜백으로 입력 정지. 오버레이는 Steam에서 실행해야 뜨는지 확인한다.

**WebGL**
- 스레드 없음, 압축 형식과 호스팅 헤더, 메모리 크기 설정.
- jslib에서 C#으로 결과 전달(`SendMessage` 또는 함수 포인터 콜백). 문자열 메모리 해제.
- 팝업 차단(6.1), 탭 전환 시 폴링(6.4), 저장 동기화(6.5).
- 개발 빌드와 출시 빌드의 크기를 기록한다.

---

## 10. UPM 배포와 버전

### 10.1 버전 규칙

- 모든 패키지가 같은 버전 번호를 쓴다. 저장소 태그 하나(`v0.3.0`)가 패키지 전체의 한 릴리스다.
- 호환이 깨지는 변경은 메이저(0.x 동안은 마이너), 기능 추가는 마이너, 수정은 패치.
- `CHANGELOG.md`는 패키지마다 두고 "게임팀이 할 일" 항목을 따로 쓴다. 할 일이 없으면 "없음"이라고 쓴다.
- 공개 API를 작게 둔다. 확장을 허용하지 않는 클래스는 `sealed`, 내부 구현은 `internal`. 바뀔 수 있는 값은 `const`가 아니라 `static readonly`로 둔다(설치한 쪽 어셈블리에 값이 박히지 않게).

### 10.2 설치 방법 (README에 그대로 실음)

```json
"com.frenil.platform-services": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#v0.1.0",
"com.frenil.platform-services.steam": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.steam#v0.1.0"
```

### 10.3 업그레이드 확인 절차

릴리스마다 한 번 한다.

1. 샘플 프로젝트의 manifest를 로컬 경로에서 Git URL과 새 태그로 바꾼다.
2. 깨끗한 Library에서 열어 컴파일, EditMode, PlayMode 테스트를 돌린다.
3. 호환이 깨지는 변경이 있었다면 CHANGELOG의 할 일만 보고 고칠 수 있었는지 기록한다.
4. 설치 과정에서 나온 문제(.meta 누락, asmdef 참조, versionDefines 동작)는 패키지에 반영하고 패치 버전을 낸다. 재사용 패키지 작업에서 .meta 누락을 겪은 적이 있으므로 첫 릴리스에서 특히 본다.

---

## 11. CI (Jenkins)

| 단계 | 내용 | 실패 시 |
|---|---|---|
| 트리거 | 저장소 푸시 Webhook. 태그 푸시는 릴리스 작업 | |
| Headless 테스트 | `Tests.Headless` (.NET) | 중단 |
| EditMode, PlayMode | 샘플 프로젝트에서 패키지 테스트 실행. 가짜 구현만 사용 | 중단 |
| 빌드 | Android(AAB 또는 APK), Windows(Steam), WebGL | 해당 플랫폼 실패 기록, 나머지 계속 |
| 배포 | WebGL을 GitHub Pages에 올린다 (main만) | 중단 |
| 릴리스 | 태그 작업에서 위 단계가 모두 성공해야 GitHub 릴리스를 만든다 | 릴리스 안 함 |
| 알림 | 결과를 Webhook으로 메신저에 보낸다 (커밋, 단계별 결과, 빌드 크기) | |

- 키와 설정 파일(`google-services.json`, Adjust 토큰, Firebase 웹 설정)은 Jenkins Credentials로 넣고 저장소에 두지 않는다. 키가 없으면 해당 어댑터를 빼고 가짜 구현으로 빌드한다.
- 실제 SDK를 붙인 빌드의 동작 확인은 사람이 기기에서 한다. CI는 컴파일과 가짜 구현 테스트까지 보장한다고 README에 적는다.

---

## 12. 작업 기록 규칙

- `docs/AI.md`: 작업 단위마다 세 줄. 내가 정한 기준과 완료 조건, Claude Code에 맡긴 것, 내가 직접 확인한 것(실행, 테스트, 로그). 원인을 도구가 찾았으면 그렇게 적는다. 면접에서 그대로 말할 수 있는 수준으로 쓴다.
- `docs/platform-notes.md`: 플랫폼별 이슈의 원인, 확인 방법, 해결.
- 수치(빌드 크기, 시간)는 조건(빌드 종류, 기기, 측정 방법)과 함께 적는다.

---

## 13. 마일스톤

단계마다 끝난 상태로 면접에서 말할 수 있도록 순서를 정했다. 범위가 넘치면 아래 "줄일 때" 순서대로 줄인다.

| 단계 | 내용 | 끝났다고 보는 기준 |
|---|---|---|
| M0 (0.5일) | `[확인]` 항목 확인: Adjust 계정, Firebase WebGL, Steam 480 Cloud, versionDefines와 .tgz | 이 문서의 `[확인]` 갱신, 범위 조정 |
| M1 (1.5일) | 코어 인터페이스, 결과 타입, 미지급 대기열, 폴링 정책, FakeBackend, Headless 테스트 | 8장의 Headless 항목 통과 |
| M2 (1.5일) | WebGL: 샘플 게임, Firebase JS 로그인과 분석, 웹 결제 흉내, GitHub Pages 배포 | 공개 주소에서 로그인, 이벤트 전송, 웹 결제 폴링 시연 |
| M3 (1.5일) | Steam: 480 로그인, 업적, 오버레이 입력 정지, 결제 흐름 흉내 | Windows 빌드에서 시연 |
| M4 (1.5일) | Android: Firebase, AdMob 테스트 광고, Unity IAP, Adjust, Gradle 정리 | 실기기에서 로그인, 광고 보상, 테스트 결제 흐름 |
| M5 (1일) | 패키지 분리 마무리, v0.1.0 태그, 샘플을 Git URL로 전환, 업그레이드 확인 | 10.3 절차 1회 통과 |
| M6 (1일) | Jenkins 세 플랫폼 파이프라인, Webhook 트리거와 알림 | 태그 푸시로 릴리스까지 자동 |
| 선택 | Steam Cloud와 충돌 규칙, iOS 빌드 | |

**줄일 때 순서:** 저장(6.5) → Adjust 실제 전송(매핑 테스트만 남김) → Steam 결제 흉내 → Jenkins 릴리스 자동화(빌드까지만). 코어 대기열, WebGL, Steam 로그인은 줄이지 않는다.

---

## 14. 열린 결정

| 항목 | 현재 안 | 결정 시점 |
|---|---|---|
| 저장소와 패키지 이름 | `unity-platform-services`, `com.frenil.platform-services.*` | M0 |
| 패키지 분할 | 코어, testing, 어댑터 6개 | M5에서 실제 설치 경험으로 다시 판단 |
| Firebase 웹 로그인 방식 | 익명 로그인 기본, Google 팝업은 선택 | M2 |
| 샘플 게임 내용 | 방치형 성장 한 화면(재화, 상점, 광고 보상 버튼, 업적 하나) | M1 |
| 알림 대상 | Discord Webhook (개인 사용이 간편) | M6 |
| iOS 포함 | 제외 | M4 이후 |
