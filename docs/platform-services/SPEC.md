# unity-platform-services SPEC (초안)

작성일: 2026-11-22. 상태: 초안, M1(구조 개발) 진행 중. 광고 카테고리 1차 마무리(13장 진행 상황).

| 날짜 | 변경 |
|---|---|
| 2026-11-22 | 첫 초안 (SDK 업체 기준 패키지 분할) |
| 2026-11-22 | 기능 카테고리 기준 패키지 분할로 재작성. 카테고리 안 제공사 선택과 다중 적용 규칙, 제공사별 SDK 연결 매뉴얼, 3단 설정 창(5.4) 추가. 제공사는 `partial` 대신 제공사별 asmdef와 실행 시 등록으로 붙인다 |
| 2026-11-22 | 광고 제공사에서 Unity Ads(직접 연동 지원 종료)와 AppLovin MAX(신규 퍼블리셔 가입 중단)를 뺐다 (14장). 두 번째 실제 광고 SDK로 Yandex Mobile Ads를 넣었다. 광고 엣지케이스 처리 규칙과 확인 방법(6.3) 추가 |
| 2026-11-22 | 광고 카테고리 1차 마무리. 광고 세팅 매뉴얼(`Documentation~/setup.md`) 추가, 13장에 진행 상황 기록 |
| 2026-11-23 | 결제 카테고리 1단계: 미지급 대기열, 폴링 일정, 결제 흐름과 복구, 가짜 스토어와 가짜 서버, EditMode 테스트. 6.4에 구현에서 정한 처리 추가 |
| 2026-11-23 | 결제 카테고리 2단계: 테스트 씬에 결제 테스트 창, 확인 중 팝업, 결제 엣지케이스 시나리오 13개, 앱 재시작 흉내 추가 |
| 2026-11-23 | 결제 카테고리 3단계: Unity IAP 5 어댑터, 설정 창 항목, 연결 매뉴얼. Android 프로필 결제를 `unity-iap`로 바꿈 |
| 2026-11-23 | 결제는 여기서 멈춤(남은 일 13장). 계정 카테고리 1단계: 세션 저장과 판단, 로그인 흐름(자동 로그인, 토큰 만료 재시도, 오프라인 이어 쓰기, 계정 바뀜), fake 제공사, 가짜 서버, EditMode 테스트. 6.1에 구현에서 정한 처리 추가 |
| 2026-11-23 | 계정 카테고리 2단계: 테스트 씬 계정 창과 시나리오 15개, 샘플 사용자 ID를 로그인 결과로 교체. 자동 로그인 중 로그아웃 허용, 자동 로그인 실패 사유(`LastSignInError`) 추가 |
| 2026-11-23 | 분석 카테고리 1단계: 스키마·이름 매핑·수집 동의(순수 로직), 동시 전송 흐름, 공통 이벤트 통로(`PlatformEvents`)와 광고·결제·계정의 이벤트 내보내기, fake 제공사 둘, EditMode 테스트. 5.6과 6.2에 구현에서 정한 처리 추가 |
| 2026-11-23 | 분석 카테고리 2단계: 테스트 씬 분석 창과 시나리오 12개, `local-log` 제공사, 공통 이벤트 대기열(분석 초기화 전 이벤트 보존), 초기화 전 수집 동의, 로비 게임에 스키마·동의 질문·챕터 입장 이벤트 연결 |
| 2026-11-23 | 저장 카테고리 1단계: 저장 봉투(버전, 체크섬, 백업), 충돌 규칙, 형식 변환, 기기 사본 + 클라우드 흐름, `local-file`과 가짜 클라우드, 테스트 씬 저장 창과 시나리오 11개, 로비 진행 저장. 6.5에 구현에서 정한 처리 추가 |
| 2026-11-23 | 업적 카테고리 1단계: 기록 규칙, 기기 기록과 반영 대기, 다른 기기 달성 합치기, 가짜 플랫폼, 테스트 씬 업적 창과 시나리오 8개, 로비 업적 3개. 6.6에 구현에서 정한 처리 추가 |
| 2026-11-24 | 수명 처리(`AppLifecycle`, 멈춘 시간을 시간 제한에서 뺌), 초기화 5단계 자동화(결제 복구, 광고 보상 재전송), 웹 결제 흉내 `web-sim`과 테스트 씬 시나리오 5개, 결제 창 제공사별 카운터. `steam-sim`은 만들지 않기로 함 |
| 2026-11-24 | 광고 동의(UMP)를 계획에서 뺐다(1.1) |
| 2026-11-24 | WebGL 빌드와 프로필, Firebase JS 브리지(`firebase-web`), Pages 배포 스크립트. 제공사 `AlwaysLinkAssembly`, Steam 어셈블리 Windows 조건. 13장 |
| 2026-11-24 | M5 빈 프로젝트 Git 설치 확인, M6 조합 컴파일·태그 릴리스·알림 스크립트, Steam 제공사 셋(앱 480에서 검증), Firebase 계정·분석 어댑터(미검증). 13장 |
| 2026-11-24 | 테스트 씬을 testing 패키지 샘플(`Samples~/PlatformServicesTest`)로 옮김. `PlatformServicesConfig.FallbackProfile` 추가. 4.5, 13장 |
| 2026-11-25 | 리소스 카테고리(`content`, Addressables) 추가, 로비의 패치와 리소스 로드를 카테고리로 전환, Delivery 실행 코드 이전. 4.1, 4.2, 5.1, 5.3, 6.7, 13장 |

이 문서는 계정, 분석, 광고, 결제, 저장, 업적 기능을 **카테고리 패키지**로 나누고, 각 카테고리 안에 AdMob, Yandex 같은 **제공사 어댑터**를 골라 붙이는 UPM 패키지 묶음의 범위, 구조, 동작 규칙, 배포 방식을 정의한다. 대상 플랫폼은 Android, Steam(Windows), WebGL이다. 최종 산출물은 게임 프로젝트가 Git URL로 필요한 카테고리만 설치하는 UPM 패키지, 제공사마다 SDK 설치부터 동작 확인까지 따라 할 수 있는 연결 매뉴얼, 그리고 그 패키지를 버전으로 고정해 쓰는 샘플 게임이다.

`[확인]` 표시는 구현 첫 단계에서 실제로 확인한 뒤 이 문서를 고친다. 확인 결과가 다르면 범위를 줄이고, 줄인 사실을 README에 적는다.

---

## 1. 목표

- 기능은 **카테고리 패키지**로 나눈다. 게임팀은 필요한 카테고리만 설치한다. 광고만 필요하면 공통 패키지와 광고 패키지만 받는다.
- 카테고리 안에서 **제공사를 고른다.** 광고라면 여러 광고 SDK 중 하나만 쓰거나 여러 개를 함께 쓴다. 여러 개를 쓸 때의 규칙(우선순위 대체, 동시 전송, 단일만 허용)은 카테고리가 정한다(5.3).
- 제공사마다 **외부 SDK 연결 매뉴얼**을 패키지 안에 둔다. 처음 보는 사람이 매뉴얼만 보고 SDK 설치, 키 설정, 활성화, 동작 확인까지 할 수 있어야 한다(4.4).
- 게임 코드는 `IAuthService`, `IAnalyticsService`, `IAdService`, `IPurchaseService`, `ICloudSaveService`, `IAchievementService`만 알고, 어떤 제공사와 플랫폼 위에서 도는지는 모른다.
- 같은 샘플 게임을 Android, Steam(Windows), WebGL로 빌드하고, 플랫폼마다 다른 제공사가 붙는다.
- 플랫폼이나 설치 상태 때문에 쓸 수 없는 기능은 `#if`가 아니라 `IsSupported`로 묻는다. **새 제공사는 카테고리 패키지에 제공사 폴더 하나(asmdef, 어댑터, 매뉴얼)를 더하는 것으로 끝나야 한다.** 새 카테고리는 패키지 하나를 더하는 것으로 끝나야 한다.
- 실패 상황(응답 지연, 콜백 누락, 지급 전 앱 종료, 결과를 돌려주지 않는 웹 결제, 한 제공사만 실패)을 가짜 구현으로 골라 재현하고, 테스트로 고정한다.
- 패키지는 버전 태그로 배포하고, 샘플 프로젝트가 태그로 고정해 설치한다. 버전을 올려 개선점을 받는 과정까지 확인한다.
- Jenkins에서 테스트를 통과해야 세 플랫폼 빌드와 릴리스 태그가 나간다. WebGL 빌드는 웹에 올려 누구나 열어 볼 수 있게 한다.

### 1.1 하지 않는 것

| 항목 | 이유와 대신 하는 것 |
|---|---|
| Nintendo Switch 등 콘솔 | 개발자 계약과 개발 기기가 없다. 만들지 않았다고 README에 적고, 카테고리와 제공사 구조로 확장 방법만 설명한다 |
| 실제 결제 | 스토어 등록과 퍼블리셔 키가 없다. Unity IAP 테스트 스토어, 가짜 서버로 흐름만 재현한다. README 첫 부분에 "실결제 없음"을 적는다 |
| 실제 게임 서버 | 프로세스 안에서 도는 가짜 서버(`FakeBackend`)가 지급, 검증, 중복 방지를 흉내 낸다. 서버 구현 경험으로 말하지 않는다 |
| Steam 출시와 SteamPipe 업로드 | Valve 테스트 앱(AppID 480)만 쓴다. 자기 앱이 없어 업로드는 하지 않는다 |
| iOS | 기본 범위 밖. Mac과 Xcode로 여유가 있을 때 선택 단계로 한다 `[확인: 진행 여부]` |
| 광고 수익 최적화, SDK 내부 미디에이션 설정 | 제공사별 테스트 광고(테스트 ID, 테스트 모드)로 보상형 광고만 다룬다. 여러 제공사를 함께 쓸 때는 클라이언트에서 제공사를 고르는 우선순위 대체만 한다. 각 SDK 대시보드의 워터폴, 비딩 설정은 매뉴얼에 안내만 한다 |
| 광고 동의(GDPR, UMP) | 하지 않기로 했다(2026-11-24). 테스트 광고만 쓰고 EEA 사용자에게 출시하지 않는다. 출시하려면 광고를 불러오기 전에 AdMob UMP SDK로 동의를 받아야 한다고 광고 매뉴얼에 적는다 |
| 전면, 배너 광고 | 보상형만 구현한다. `IAdService`는 형식을 더할 수 있게 만들고, 추가 방법을 광고 패키지 README에 적는다 |

---

## 2. 공고 요건과의 연결 (README에는 넣지 않음)

| 공고 | 이 프로젝트에서 보여 줄 것 |
|---|---|
| 결제, 광고, 로그인 외부 SDK 연동 (Firebase, Adjust) | Firebase Auth와 Analytics, Adjust, AdMob, Yandex Mobile Ads, Unity IAP, Steamworks 어댑터. 이벤트 이름을 SDK별로 바꿔 보내는 매핑 |
| Steam, WebGL 등 모바일 외 플랫폼 | Steam(480) 로그인과 업적, 오버레이 처리, WebGL에서 JS SDK 연결과 웹 결제 흉내 |
| 사내 공용 프레임워크 제작과 유지보수 | 카테고리 패키지 분리, 제공사 선택과 다중 적용, SDK 연결 매뉴얼, 버전 규칙, CHANGELOG, 샘플 프로젝트의 버전 업그레이드 |
| 멀티플랫폼 빌드 지원 | 한 Jenkins 파이프라인에서 Android, Windows, WebGL 빌드. Gradle 의존성 정리 기록 |
| Git UPM, Webhook, Jenkins | Git URL과 태그 설치, 푸시 트리거와 빌드 결과 알림 |
| AI 도구 활용 사례 | `docs/AI.md`에 작업마다 직접 정한 것, 맡긴 것, 확인한 것을 남긴다 (12장) |

실무 경력과 섞지 않는다. 실무 SDK 연동은 모바일(Gamebase, GPGS, Firebase, AdMob, 감마니아 웹 결제)이고, 이 프로젝트는 그 경험을 모바일 외 플랫폼과 공용 패키지 형태로 옮겨 본 개인 작업이다.

---

## 3. 환경

| 항목 | 값 |
|---|---|
| Unity | 6000.3.9f1 (Lobby Flow와 같은 버전) |
| 직렬화 | Force Text, Visible Meta Files |
| 비동기 | Unity 6 `Awaitable`. UniTask 의존성을 넣지 않는다(설치하는 게임팀에 추가 의존을 강요하지 않기 위해). 순수 로직 계층은 비동기를 쓰지 않는다(5.7) |
| UI(샘플만) | `com.frenil.uisystem` (Git URL). 패키지 자체는 UI에 의존하지 않는다 |
| 빌드 대상 | Android, Windows(Steam), WebGL. iOS는 선택 |
| CI | 개발 PC의 Jenkins (Lobby Flow와 같은 환경) |
| WebGL 호스팅 | GitHub Pages `[확인: 압축 형식과 헤더. Brotli 헤더를 못 주면 Gzip이나 압축 해제 대체 사용]` |

### 3.1 외부 SDK와 설치 경로

"감지"는 제공사 asmdef가 SDK 설치 여부를 아는 방법이다(4.3). 패키지로 설치되는 SDK는 `versionDefines`로 자동 감지하고, `Assets/`로 들어오는 SDK는 Scripting Define Symbol을 넣어 알린다.

| SDK | 카테고리.제공사 | 플랫폼 | 설치 경로 | 감지 | 계정과 키 |
|---|---|---|---|---|---|
| Firebase Unity SDK (Auth, Analytics) | auth.firebase, analytics.firebase | Android | Google 제공 .tgz를 manifest에 등록 `[확인: 최신 버전과 Unity 6 지원]` | versionDefines `[확인: .tgz 설치에서 동작]` | 무료 Firebase 프로젝트. `google-services.json`은 커밋하지 않는다 |
| Firebase JS SDK (Auth, Analytics) | auth.firebase-web, analytics.firebase-web | WebGL | jslib에서 CDN 모듈을 불러온다. Unity SDK는 WebGL을 지원하지 않는다 `[확인]` | 없음(외부 SDK를 C#에서 참조하지 않으므로 항상 컴파일, WebGL에서만 등록) | 같은 Firebase 프로젝트의 웹 앱 설정. 웹 설정값은 공개돼도 되는 값이지만 저장소에는 예시 파일만 둔다 |
| Adjust Unity SDK | analytics.adjust | Android | Git URL UPM `[확인: 공식 UPM 경로와 v5 API]` | versionDefines | Adjust 계정과 앱 토큰, sandbox 환경 `[확인: 개인이 무료로 받을 수 있는지. 안 되면 Adjust 어댑터는 컴파일과 매핑 테스트까지만]` |
| Google Mobile Ads (AdMob) | ads.admob | Android | **확인(2026-11-22)**: 플러그인 11.7.0 `.unitypackage`를 `Assets/`에 임포트, EDM은 Unity 레지스트리 `com.unity.external-dependency-manager` 2.1.1. OpenUPM 경로는 미검증 | 심볼 `PS_SDK_ADMOB` (Assets 설치라 versionDefines로 감지 안 됨. 확인함) | 계정 없이 Google 공개 테스트 앱 ID와 테스트 광고 단위 ID 사용. 에디터 Play에서 대체 광고로 초기화·불러오기·표시·보상까지, Android APK(BlueStacks)에서 테스트 광고 표시까지 확인함 |
| Yandex Mobile Ads | ads.yandex | Android | **확인(2026-11-22)**: OpenUPM scoped registry(범위 `com.yandex`, `com.google.external-dependency-manager`)로 `com.yandex.mobileads` 8.6.0. Google EDM 의존은 Unity가 꺼진 자리표시 패키지로 채우고 Unity EDM이 동작 | versionDefines `PS_SDK_YANDEX` (UPM이라 자동, 확인함) | 앱 ID, SDK 키 없음. 데모 광고 단위 `demo-rewarded-yandex`. 에디터는 광고 표시 미지원. AdMob과 함께 APK 빌드, BlueStacks 데모 광고 표시까지 확인함 (계정 없이 동작) |
| Unity IAP (`com.unity.purchasing`) | purchase.unity-iap | Android, 에디터 | Unity 레지스트리 5.5.1 (`StoreController` API, 5.0.0 이상) | versionDefines | Play Console 없이 에디터 테스트 스토어. 실기기 실결제 테스트는 하지 않는다 |
| Steamworks.NET | auth.steam, purchase.steam-sim, cloudsave.steam-cloud, achievements.steam | Windows | Git URL UPM `[확인: 태그]` | versionDefines | 계정 없이 AppID 480. `steam_appid.txt`를 빌드 폴더에 둔다. Steam 클라이언트 실행과 로그인 필요 |
| External Dependency Manager | (공통) | Android | Firebase, AdMob이 함께 가져온다. Yandex는 Google EDM을 요구하지만 Unity EDM 하나로 정리한다 | 해당 없음 | 없음 |

---

## 4. 패키지 구성

### 4.1 분할 기준

두 단계로 나눈다. **1단계는 카테고리 패키지**, **2단계는 카테고리 안의 제공사 어셈블리**다.

- 게임팀은 공통 패키지와 필요한 카테고리 패키지만 설치한다. 카테고리 패키지끼리는 서로 참조하지 않는다. 광고 패키지 하나만 설치해도 컴파일된다.
- 제공사 어댑터는 카테고리 패키지 안에 제공사별 asmdef로 들어 있다. 해당 SDK가 설치돼 있을 때만 컴파일된다(4.3). 게임팀은 원하는 SDK를 설치하고 프로필에 제공사를 등록하는 것으로 고른다.
- 공통 패키지는 외부 SDK를 하나도 필수로 참조하지 않는다. SDK가 없어도 컴파일된다.

| 패키지 | 내용 | 필수 의존 |
|---|---|---|
| `com.frenil.platform-services` | 공통: `Result`, 오류 범주, 서비스 상태, 제공사 등록과 조합, 프로필, 초기화 순서, 수명 처리, 메인 스레드 전달, 플레이어 식별(`IPlayerContext`), 공유 SDK 초기화(Firebase, Steamworks), 설정 창 | 없음 |
| `com.frenil.platform-services.auth` | 계정: `IAuthService`, 서버 검증 흐름 | 공통 |
| `com.frenil.platform-services.analytics` | 분석: `IAnalyticsService`, `AnalyticsSchema`, 이벤트 매핑, 수집 동의 | 공통 |
| `com.frenil.platform-services.ads` | 광고: `IAdService`, 다중 제공사 우선순위 대체, 보상 대기열, 광고 위치(placement) 매핑 | 공통 |
| `com.frenil.platform-services.purchase` | 결제: `IPurchaseService`, 미지급 대기열, 결제 상태 전이, 웹 결제 폴링 정책 | 공통 |
| `com.frenil.platform-services.cloudsave` | 저장: `ICloudSaveService`, 저장 형식 버전, 충돌 규칙 | 공통 |
| `com.frenil.platform-services.achievements` | 업적: `IAchievementService` | 공통 |
| `com.frenil.platform-services.content` | 리소스: `IContentService`, 원격 카탈로그 확인, 라벨 다운로드와 이어 받기, 리소스 로드와 반환, 보유 수 | 공통 |
| `com.frenil.platform-services.testing` | `FakeBackend`, 시나리오 주입, 디버그 패널. 카테고리별 부분은 해당 카테고리 패키지가 설치돼 있을 때만 컴파일 | 공통 |

- 광고 보상과 결제 지급은 서버 요청에 사용자 ID가 필요하다. 이를 위해 광고, 결제 패키지가 계정 패키지를 요구하지 않는다. 공통 패키지의 `IPlayerContext`에서 현재 사용자 ID를 읽는다. 계정 패키지가 설치돼 있으면 로그인 결과로 채우고, 없으면 게임 코드가 직접 채운다.
- 모든 패키지는 같은 저장소에 두고 버전을 함께 올린다(10장). 따로 올리는 이득보다 호환 조합을 관리하는 비용이 크다고 본다.

### 4.2 카테고리별 제공사

모든 카테고리에 SDK 없이 항상 컴파일되는 `fake` 제공사가 있다. 에디터와 테스트, CI 빌드에서 쓴다.

| 카테고리 | 제공사 ID | 플랫폼 | 외부 SDK |
|---|---|---|---|
| auth | `firebase` | Android | Firebase Unity SDK |
| auth | `firebase-web` | WebGL | Firebase JS SDK (jslib) |
| auth | `steam` | Windows | Steamworks.NET |
| analytics | `firebase` | Android | Firebase Unity SDK |
| analytics | `firebase-web` | WebGL | Firebase JS SDK (jslib) |
| analytics | `adjust` | Android | Adjust Unity SDK |
| analytics | `local-log` | 전체 | 없음. Steam처럼 분석 SDK가 없는 플랫폼에서 파일로 남긴다 |
| ads | `admob` | Android | Google Mobile Ads |
| ads | `yandex` | Android | Yandex Mobile Ads (에디터는 광고 표시 미지원) |
| purchase | `unity-iap` | Android, 에디터 | Unity IAP |
| purchase | `steam-sim` | Windows | Steamworks.NET (오버레이만 실제, 결제는 흉내) |
| purchase | `web-sim` | WebGL | 없음 (정적 결제 페이지와 폴링) |
| cloudsave | `local-file` | 전체 | 없음 |
| cloudsave | `steam-cloud` | Windows | Steamworks.NET |
| achievements | `steam` | Windows | Steamworks.NET |
| content | `addressables` | 전체 | Addressables (`com.unity.addressables`) |

- 구현하지 않고 매뉴얼에서 "같은 방법으로 붙인다"고만 설명하는 확장 예: auth `gpgs`, achievements `gpgs`, ads `ironsource`.

### 4.3 카테고리 패키지 내부 구조와 제공사 폴더 규칙

광고 패키지를 예로 든다. 다른 카테고리도 같은 모양이다.

```
com.frenil.platform-services.ads/
├─ package.json, README.md, CHANGELOG.md, LICENSE.md
├─ Runtime/
│  ├─ Core/              순수 로직 (noEngineReferences: 우선순위 선택, 보상 대기열)
│  └─ Unity/             IAdService, 조합 구현, 제공사 기반 클래스, 단축 진입점
├─ Providers/
│  ├─ AdMob/             Frenil.PlatformServices.Ads.AdMob.asmdef + 어댑터 + 등록
│  │  └─ Editor/         Frenil.PlatformServices.Ads.AdMob.Editor.asmdef (SDK 설정 파일 연결, 같은 조건부 컴파일)
│  ├─ Yandex/           Frenil.PlatformServices.Ads.Yandex.asmdef (+ Editor/)
│  └─ Fake/              Frenil.PlatformServices.Ads.Fake.asmdef (항상 컴파일)
├─ Editor/               제공사 카탈로그(ProviderDescriptor), 설정 창의 광고 화면 (SDK 참조 없음, 항상 컴파일)
├─ Tests/
│  ├─ Editor/            EditMode
│  └─ Runtime/           PlayMode (Fake 제공사와 가짜 SDK 콜백으로)
├─ Documentation~/
│  ├─ index.md           카테고리 개요, 다중 제공사 규칙, 제공사 목록
│  └─ providers/
│     ├─ admob.md
│     └─ yandex.md
└─ Samples~/QuickStart/
```

**제공사 asmdef 규칙**

- 이름: `Frenil.PlatformServices.<카테고리>.<제공사>`.
- 참조: 카테고리 `Runtime/Unity` 어셈블리와 SDK 어셈블리.
- `versionDefines`: SDK 패키지 이름을 리소스로 두고 `PS_SDK_<제공사>` 심볼을 정의한다.
- `defineConstraints: ["PS_SDK_<제공사>"]`: 심볼이 없으면 어셈블리가 컴파일되지 않는다. 그래서 SDK가 없는 제공사는 아무 오류도 내지 않고 빠진다.
- `includePlatforms`: 제공사가 동작하는 플랫폼만(예: AdMob은 Android와 Editor).
- SDK가 `.unitypackage`로 `Assets/`에 들어오면 `versionDefines`가 감지하지 못한다. 이때는 Scripting Define Symbols에 같은 `PS_SDK_<제공사>`를 넣는다. 설정 창이 SDK 타입이 있는지 검사하고 심볼을 넣는 버튼을 준다.
- `[확인]` `defineConstraints`가 같은 asmdef의 `versionDefines` 심볼을 보는지, .tgz로 설치한 SDK에도 동작하는지 M0에서 확인한다.
- 카테고리 공통 코드(`Runtime/`)는 제공사를 이름으로 알지 않는다. `partial`이나 `#if PS_SDK_*`로 제공사 코드를 공통 클래스에 붙이지 않는다. 쓰지 않는 제공사의 코드가 공통 어셈블리에 남지 않게 하려는 것이다. 제공사는 등록(5.3)으로만 연결된다.
- 제공사 어셈블리에는 `AssemblyInfo.cs`에 `[assembly: AlwaysLinkAssembly]`를 둔다. 게임 코드는 제공사를 참조하지 않고 프로필로만 고르므로, 없으면 IL2CPP 코드 제거가 어셈블리를 통째로 빼 등록(5.3)이 사라진다(2026-11-24 WebGL 빌드에서 `local-file`이 미지원으로 나와 찾음).
- 플랫폼 정의로 자기 코드를 끄는 SDK(Steamworks.NET은 WebGL 등에서 `DISABLESTEAMWORKS`)는 `includePlatforms`의 Editor만으로는 부족하다. 에디터 빌드 대상이 그 플랫폼이면 타입이 없어 컴파일 오류가 난다. `defineConstraints`에 플랫폼 심볼(`UNITY_STANDALONE_WIN`)을 더한다.
- SDK가 없는 제공사의 소스 파일은 설치된 패키지 폴더(`Library/PackageCache`)에 읽기 전용으로 남지만 컴파일되지 않아 어셈블리와 빌드에는 들어가지 않는다.

**공유 SDK 초기화**

Firebase와 Steamworks는 여러 카테고리가 함께 쓴다. `FirebaseApp.CheckAndFixDependenciesAsync`, `SteamAPI.Init`, 매 프레임 `SteamAPI.RunCallbacks`, `SteamAPI.Shutdown`이 카테고리마다 중복되면 안 된다. 그래서 공통 패키지의 `Vendors/Firebase/`, `Vendors/Steamworks/`에 같은 조건부 컴파일 규칙의 asmdef를 두고 초기화를 한 번만 한다. 카테고리 제공사(예: `Auth.Steam`, `Achievements.Steam`)는 이 어셈블리를 참조한다.

**새 제공사 추가 절차** (README에 그대로 싣는다)

1. `Providers/<이름>/` 폴더와 asmdef를 만들고 위 규칙대로 심볼과 플랫폼을 정한다.
2. 카테고리의 제공사 기반 클래스를 상속해 어댑터를 만든다. SDK 콜백은 메인 스레드로 넘긴다(5.5).
3. 등록 코드를 둔다(5.3). `AssemblyInfo.cs`에 `[assembly: AlwaysLinkAssembly]`를 둔다.
4. `Documentation~/providers/<id>.md` 매뉴얼을 4.4 형식으로 쓴다.
5. 카테고리 Editor 어셈블리의 제공사 카탈로그에 `ProviderDescriptor`를 더한다(설정 항목, 감지 방법, 매뉴얼 경로). SDK 설정 파일 연결과 프로젝트 설정 검사가 필요하면 `Providers/<이름>/Editor/`에 둔다(5.4).
6. 가짜 SDK 콜백으로 PlayMode 테스트를 더한다.

### 4.4 SDK 연결 매뉴얼

제공사마다 `Documentation~/providers/<제공사 ID>.md` 하나. `Documentation~`는 Unity가 임포트하지 않아 게임 프로젝트를 무겁게 하지 않고, GitHub에서 바로 읽힌다. 설정 창은 제공사마다 매뉴얼 링크를 연다.

모든 매뉴얼은 같은 절을 같은 순서로 가진다.

| 절 | 내용 |
|---|---|
| 지원 범위 | 플랫폼, 광고 형식 등 기능 범위, 검증한 SDK 버전과 Unity 버전 |
| 설치 | SDK 설치 경로(Unity 레지스트리, OpenUPM, Git URL, .tgz, .unitypackage)와 그대로 붙여 넣을 manifest 줄이나 명령 |
| 계정과 키 | 필요한 계정, 테스트 ID, 키를 넣는 위치, 커밋하지 않을 파일 |
| 프로젝트 설정 | Android manifest 메타데이터, Gradle과 EDM 설정, 플레이어 설정 |
| 활성화 | 심볼이 잡혔는지 확인하는 방법, 프로필에 제공사 등록 |
| 동작 확인 | 테스트 광고 표시, 테스트 로그인 등 첫 성공까지의 단계와 기대 로그 |
| 함께 쓸 때 | 같은 카테고리의 다른 제공사와 동시에 설치할 때의 충돌(Gradle 라이브러리 버전, manifest 병합, 미디에이션 어댑터 중복)과 해결 |
| 문제 해결 | 겪은 오류의 원인과 해결. `docs/platform-notes.md`의 해당 항목과 연결 |
| 제거 | 제공사를 뺄 때 지울 패키지, 심볼, 설정 |

- 직접 따라 해서 성공한 절만 "검증함(날짜, SDK 버전)"으로 표시한다. 따라 하지 않은 절은 `[미검증]`으로 둔다.
- 카테고리 `Documentation~/index.md`에 제공사 비교표(플랫폼, 필요 계정, 무료 테스트 가능 여부, 함께 쓸 수 있는지)를 둔다.

### 4.5 저장소 구조

저장소 루트가 그대로 Unity 프로젝트다. 패키지 개발과 샘플 게임을 겸한다.

```
unity-platform-services/          Unity 프로젝트 (개발과 샘플을 겸함)
├─ Assets/                         샘플 게임 씬, 스크립트, 플랫폼별 프로필 에셋
├─ Packages/
│  ├─ manifest.json
│  ├─ com.frenil.platform-services/
│  │  ├─ Runtime/
│  │  │  ├─ Core/          순수 로직 (noEngineReferences: 조합 규칙, 초기화 순서)
│  │  │  └─ Unity/         Awaitable 래퍼, 진입점, 등록, 수명 처리, 메인 스레드 전달
│  │  ├─ Vendors/
│  │  │  ├─ Firebase/      공유 초기화 (Firebase SDK가 있을 때만)
│  │  │  └─ Steamworks/    공유 초기화 (Steamworks.NET이 있을 때만)
│  │  ├─ Editor/           설정 창, 프로필 인스펙터
│  │  ├─ Tests/
│  │  └─ Documentation~/   전체 개요, 설치 안내, 카테고리 목록
│  ├─ com.frenil.platform-services.auth/
│  ├─ com.frenil.platform-services.analytics/
│  ├─ com.frenil.platform-services.ads/
│  ├─ com.frenil.platform-services.purchase/
│  ├─ com.frenil.platform-services.cloudsave/
│  ├─ com.frenil.platform-services.achievements/
│  └─ com.frenil.platform-services.testing/
│     └─ Samples~/PlatformServicesTest/   테스트 씬 샘플(원본). 개발 프로젝트는 Assets/Samples/에 사본을 둔다
├─ ProjectSettings/
├─ Tests.Headless/                 각 패키지의 Runtime/Core만 참조하는 .NET 테스트 프로젝트 (Unity 없이 실행)
├─ ci/                             Jenkinsfile, 빌드 스크립트, 알림 스크립트
└─ docs/                           SPEC.md, AI.md, platform-notes.md
```

- `Packages/` 아래 패키지는 임베디드 패키지로 바로 로드된다. 개발 중에는 이 상태로 쓴다.
- 실제 설치 경로 검증(10.3)은 저장소 밖의 빈 Unity 프로젝트에서 Git URL과 태그로 설치해 한다.
- 테스트 씬은 testing 패키지의 샘플이 원본이다. 게임 프로젝트는 Package Manager ▸ Samples ▸ Import로 가져오고, 이 개발 프로젝트는 같은 자리(`Assets/Samples/<패키지>/<버전>/<샘플>`)에 사본을 두되 git에는 올리지 않는다. 에디터를 켤 때 사본이 없으면 복사하고(`TestingSample`), 사본에서 고친 것은 **Tools ▸ Platform Services ▸ 테스트 샘플을 패키지에 되돌리기**로 원본에 넣는다. CI는 Unity를 켜기 전에 `ci/import-samples.ps1`로 복사한다.
- 샘플 씬과 프리팹을 자동으로 만드는 빌더 에디터 코드는 커밋하지 않는다(.gitignore). 빌더가 만든 씬과 프리팹은 커밋한다. 커밋되는 문서에는 빌더를 적지 않는다.

---

## 5. 구조

### 5.1 서비스 인터페이스

모든 서비스가 공통으로 가진다.

| 멤버 | 의미 |
|---|---|
| `bool IsSupported` | 이 플랫폼과 설치 상태에서 쓸 수 있는지. 미지원이면 게임 UI가 기능을 숨긴다 |
| `ServiceState State` | 초기화 전, 초기화 중, 준비됨, 실패 |
| `Awaitable<Result> InitializeAsync()` | 초기화. 여러 번 불러도 한 번만 실행된다 |
| `IReadOnlyList<string> ActiveProviders` | 실제로 동작 중인 제공사 ID. 디버그 패널과 로그용 |

| 서비스 | 패키지 | 주요 동작 |
|---|---|---|
| `IAuthService` | auth | 로그인, 로그아웃, 현재 사용자 ID, 서버 검증용 토큰 얻기, 로그인 상태 변경 이벤트 |
| `IAnalyticsService` | analytics | `Track(eventName, params)`, 사용자 속성, 수집 동의 상태 |
| `IAdService` | ads | 광고 위치별 보상형 광고 준비 여부, 불러오기, 표시. 결과는 완료, 중도 닫음, 실패로 나누고 표시한 제공사를 담는다 |
| `IPurchaseService` | purchase | 상품 목록, 구매, 미지급 복구, 구매 결과 이벤트 |
| `ICloudSaveService` | cloudsave | 슬롯 저장과 불러오기, 저장 시각과 버전 |
| `IAchievementService` | achievements | 업적 달성, 진행도, 목록 |
| `IContentService` | content | 원격 카탈로그 확인, 라벨 크기와 다운로드, 받아 둔 리소스로 시작, 리소스 로드와 화면 단위 반환 |
| `IPlayerContext` | 공통 | 현재 사용자 ID와 변경 이벤트. auth가 있으면 auth가 채우고, 없으면 게임이 채운다 |

### 5.2 결과와 오류

예외를 던지지 않고 `Result` / `Result<T>`로 돌려준다. 오류는 게임 UI가 안내를 고를 수 있는 범주로 나눈다.

| 범주 | 예 | 게임 쪽 기본 안내 |
|---|---|---|
| `Cancelled` | 사용자가 결제나 로그인 창을 닫음 | 안내 없음 |
| `NotSupported` | 플랫폼 미지원, 제공사 미설치 | 기능 숨김 |
| `NotReady` | 광고 미준비, 초기화 전 | 잠시 후 다시 |
| `Network` | 타임아웃, 오프라인 | 재시도 |
| `Sdk` | SDK가 돌려준 오류 코드 | 원문 코드를 로그에 남기고 일반 안내 |
| `Backend` | 서버 검증 실패, 한도 초과 | 서버가 준 사유별 안내 |
| `Pending` | 결제는 됐을 수 있으나 지급 확인 전 | "확인 중, 확인되면 지급" |

SDK 원문 오류 코드와 제공사 ID를 `Result`에 함께 담고 버리지 않는다. 게임팀이 문의를 받았을 때 어느 제공사에서 무슨 오류가 났는지 찾을 수 있어야 한다.

### 5.3 제공사 등록, 선택, 조합

**등록**

- 컴파일된 제공사 어셈블리는 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`로 자기 팩토리를 공통 패키지의 `ProviderRegistry`에 `(카테고리, 제공사 ID)`로 등록한다. 컴파일되지 않은 제공사는 등록도 없다.
- 설정 창이 보여 주는 제공사 목록은 등록이 아니라 카테고리 Editor 어셈블리의 제공사 카탈로그에서 온다(5.4). SDK가 없어 컴파일되지 않은 제공사도 목록에 나와야 하기 때문이다. "컴파일됐는지"는 제공사 어셈블리가 로드돼 있는지로 판단한다.
- IL2CPP 코드 제거에 대비해 팩토리와 어댑터 생성자에 `[Preserve]`를 붙인다 `[확인: Android IL2CPP, WebGL 출시 빌드에서 등록이 살아 있는지]`.

**선택**

- 빌드 대상별 `PlatformServicesProfile` ScriptableObject가 카테고리마다 쓸 제공사 ID 목록과 제공사별 설정(앱 키, 광고 위치별 광고 단위 ID 등)을 가진다. 목록 순서가 우선순위다.
- 예: Android 프로필은 auth `[firebase]`, analytics `[firebase, adjust]`, ads `[yandex, admob]`, purchase `[unity-iap]`, cloudsave `[local-file]`.
- 프로필에 적었는데 컴파일되지 않은 제공사는 건너뛰고 개발 빌드에서 경고한다. 남는 제공사가 없으면 `IsSupported == false`인 빈 구현이 들어간다(null을 돌려주지 않는다).
- 키 같은 비밀 값은 프로필에 직접 넣지 않고 커밋하지 않는 별도 에셋이나 빌드 시 주입으로 받는다(11장). 테스트 ID는 프로필에 넣어도 된다.

**조합 방식**

카테고리마다 여러 제공사를 어떻게 함께 쓰는지가 다르다. 카테고리 패키지가 방식을 정하고, 공통 패키지는 방식별 기반 구현을 준다.

| 카테고리 | 여러 제공사 | 방식 | 규칙 |
|---|---|---|---|
| auth | 하나만 | 단일 | 플랫폼 계정에 묶인다. 둘 이상 적으면 설정 창이 오류를 표시하고, 런타임은 첫 번째만 쓴다 |
| analytics | 여러 개 | 동시 전송 | 한 번의 `Track`이 모든 제공사로 간다. 하나가 실패해도 나머지는 계속 보낸다 |
| ads | 여러 개 | 우선순위 대체 | 6.3 |
| purchase | 하나만 | 단일 | 스토어가 플랫폼에 묶인다 |
| cloudsave | 하나만 | 단일 | 저장 원본이 둘이면 충돌 규칙이 복잡해져 허용하지 않는다 |
| achievements | 하나만 | 단일 | 플랫폼 계정에 묶인다 |
| content | 하나만 | 단일 | 리소스 시스템은 하나다 |

**진입점**

- 게임 코드는 `PlatformServices.Get<IAdService>()` 또는 카테고리 패키지가 주는 단축 진입점(`PlatformAds.Service` 등)으로 서비스를 꺼낸다. 카테고리 패키지를 설치하지 않았으면 해당 타입이 없어 게임 코드가 컴파일되지 않는다. 설치하지 않은 기능은 쓰지 않는다는 뜻이므로 의도한 동작이다.
- 에디터와 개발 빌드는 디버그 패널에서 카테고리별로 `fake` 제공사로 바꿔 끼울 수 있다.

**초기화 순서**

카테고리는 자기 초기화 단계를 공통 패키지에 알린다. 진입점이 단계 순서대로 초기화하고, 설치되지 않은 카테고리는 건너뛴다. 게임 코드는 순서를 몰라도 된다.

1. 수집 동의 확인
2. 공유 SDK 초기화(Firebase, Steamworks), content
3. auth
4. analytics, ads, purchase, cloudsave, achievements (병렬)
5. purchase의 미지급 복구, ads의 보상 대기열 재요청

- content는 2단계다. 시작 패치를 로그인보다 먼저 하는 게임을 위해 서비스 호출이 스스로 초기화를 먼저 확인한다. `PlatformServices.InitializeAsync` 전에 `PlatformContent.Service.CheckAsync`를 불러도 된다(이때 프로필로 모든 서비스가 만들어지지만 다른 카테고리의 설정은 늦게 읽으므로 상관없다, 2026-11-25).
- 1단계(수집 동의)는 게임이 서비스 초기화 전에 묻는다. 분석 서비스는 초기화 전에도 저장된 동의를 읽고 쓴다(2026-11-23).
- 3단계의 자동 로그인은 4단계의 분석보다 먼저 끝나므로, 공통 이벤트 통로는 기록자(분석)가 없는 동안 나간 이벤트를 최근 64개까지 쌓아 두고 분석이 준비되면 넘긴다. 분석이 설치되지 않았으면 오래된 것부터 버린다(2026-11-23).
- 서비스는 Ready가 된 직후 한 번 `OnReady`를 받는다. 저장과 업적은 여기서 지난 실행의 업로드·반영 대기를 다시 보낸다.
- 5단계는 따로 단계를 두지 않고 각 카테고리가 맡는다(2026-11-24). 결제는 `OnReady`와 사용자 변경 때 미지급 복구를 스스로 시작한다. 광고 보상 대기열은 서비스가 아니라 `PlatformAds.ConfigureRewards`로 연결되므로 로그인(사용자 변경) 때 다시 보낸다. 게임은 두 `Granted` 알림을 `PlatformServices.InitializeAsync` 전에 구독하고, 직접 부를 필요가 없다. 이미 도는 복구·재전송을 또 부르면 그것이 끝나기를 기다려 결과를 돌려준다(같은 요청을 두 번 보내지 않음).

### 5.4 설정 창 (에디터)

메뉴 `Window > Frenil > Platform Services`. 공통 패키지의 Editor 어셈블리에 있다. 기능용 에디터 도구이므로 커밋한다. 게임팀은 manifest를 직접 고치지 않고 이 창에서 카테고리와 제공사를 고른다.

창은 세 단계 화면으로 내려간다. 위쪽에 경로 표시(`플랫폼 > 광고 > AdMob`)와 뒤로 가기, 그리고 프로필을 고를 빌드 대상(Android, Windows, WebGL)이 있다.

```
[1. 플랫폼]                 [2. 카테고리: 광고]           [3. 제공사: AdMob]
 광고   [v] ──클릭──▶        AdMob     [v] ──클릭──▶       [SDK 설치 매뉴얼]
 결제   [ ]                  Yandex    [ ]                  Android 앱 ID [________]
 계정   [ ]                  (fake ...)                     iOS 앱 ID     [________]
 ...                         (우선순위 순서 변경)           광고 위치별 광고 단위 ID
                                                            [Google Mobile Ads Settings]
```

**1. 플랫폼 화면 (카테고리 목록)**

- 공통 패키지가 알고 있는 카테고리 7개(auth, analytics, ads, purchase, cloudsave, achievements, content)를 모두 보여 준다. 설치하지 않은 카테고리도 목록에 나온다.
- 체크 표시는 해당 카테고리 패키지가 설치돼 있는지다.
- 카테고리 버튼을 누르면:
  - 설치 안 됨 → 확인 창 뒤에 카테고리 패키지를 설치한다(`UnityEditor.PackageManager.Client.Add`). 주소는 지금 설치된 공통 패키지와 같은 저장소, 같은 태그에서 `path`만 바꿔 만든다. 그래서 공통 패키지와 카테고리 패키지의 버전이 어긋나지 않는다. 설치되면 카테고리의 공통 스크립트(서비스 인터페이스, 조합, 대기열)가 프로젝트에 들어온다.
  - 설치됨 → 카테고리 화면으로 이동한다.
- 카테고리 제거는 카테고리 화면 아래의 제거 버튼으로 한다. 프로필에서 그 카테고리를 쓰고 있으면 함께 지울지 묻는다.
- `[확인]` 임베디드 패키지(이 저장소에서 개발할 때)와 Git URL로 설치된 경우 모두에서 공통 패키지의 출처와 태그를 읽어 같은 태그의 주소를 만들 수 있는지(`PackageInfo.FindForAssembly`).

**2. 카테고리 화면 (제공사 목록)**

- 이 카테고리가 지원하는 제공사를 모두 보여 준다. SDK가 없어 컴파일되지 않은 제공사도 나와야 하므로, 제공사 목록은 카테고리 패키지의 Editor 어셈블리에 있는 **제공사 카탈로그**(`ProviderDescriptor`: ID, 표시 이름, 플랫폼, SDK 감지 방법, SDK 패키지 이름, 매뉴얼 경로, 설정 항목)에서 읽는다. Editor 어셈블리는 SDK를 참조하지 않아 항상 컴파일된다.
- 제공사마다 상태를 하나로 보여 준다.

  | 상태 | 뜻 |
  |---|---|
  | SDK 없음 | SDK가 감지되지 않아 제공사 어셈블리가 컴파일되지 않았다 |
  | 심볼 필요 | SDK가 `Assets/`에 있지만 `PS_SDK_*` 심볼이 없어 컴파일되지 않았다. 제공사 화면에서 심볼을 넣는다 |
  | 설치됨 | SDK가 있고 컴파일됐지만 현재 빌드 대상 프로필에 등록되지 않았다 |
  | 적용됨 | 프로필에 등록돼 실행 때 쓰인다 (체크 표시) |
  | 설정 필요 | 적용됐지만 필수 설정(앱 ID 등)이 비었거나 프로젝트 설정 검사가 실패했다 |

- 체크 표시를 켜고 끄면 현재 빌드 대상 프로필에 제공사를 등록하거나 뺀다. SDK 없음 상태에서는 켤 수 없고, 매뉴얼로 안내한다.
- 조합 방식이 우선순위 대체인 카테고리(ads)는 적용된 제공사의 순서를 바꿀 수 있다. 단일 카테고리는 하나만 켤 수 있다.
- 제공사 이름을 누르면 제공사 화면으로 이동한다.

**3. 제공사 화면 (SDK 설정)**

- **SDK 설치 매뉴얼** 버튼: 설치된 패키지 안의 `Documentation~/providers/<id>.md`를 기본 프로그램으로 연다. 같은 문서의 GitHub 주소(현재 태그)도 함께 보여 준다. 매뉴얼에 SDK 다운로드 링크와 세팅 방법이 들어 있다(4.4).
- **SDK 설치** 버튼: SDK가 UPM으로 설치되는 경우(Unity 레지스트리, Git URL, OpenUPM 같은 scoped registry)에만 보인다. `.unitypackage`로 받는 SDK는 버튼 대신 매뉴얼의 설치 절로 안내한다.
- **설정 입력**: 제공사 카탈로그의 설정 항목대로 입력란을 만든다. AdMob이면 Android 앱 ID, iOS 앱 ID, 광고 위치별 광고 단위 ID, 테스트 모드. 값은 제공사별 설정 에셋(`Assets/PlatformServices/Settings/<카테고리>/<제공사>.asset`)에 저장하고 프로필이 참조한다. iOS 값은 지금 범위 밖이지만 입력과 저장은 받는다.
- **SDK 설정 파일 연결**: SDK가 자체 설정 파일을 쓰는 경우(AdMob의 `GoogleMobileAdsSettings`, Firebase의 `google-services.json`) 그 파일을 찾아 선택하는 버튼을 둔다. 파일이 없으면 만드는 방법을 매뉴얼 해당 절로 안내한다.
  - 이 창의 값과 SDK 설정 파일의 값이 다르면 경고하고, "SDK 설정에 반영" 버튼으로 이 창의 값을 SDK 설정에 쓴다. 기준 값은 이 창(설정 에셋)이다.
  - SDK 설정 파일을 읽고 쓰는 코드는 SDK 타입을 알아야 하므로 제공사의 Editor 어셈블리(`Providers/<제공사>/Editor/`, 런타임 어셈블리와 같은 조건부 컴파일)에 둔다. SDK가 없으면 이 버튼들은 비활성화된다.
  - `[확인]` 각 SDK 설정 파일의 위치와 형식(SDK 버전마다 바뀔 수 있어 매뉴얼에 검증한 버전을 적는다).
- **검사**: 프로젝트 설정 검사(Android manifest의 앱 ID, `steam_appid.txt` 후처리 등)를 돌리고, 실패 항목에 매뉴얼의 해당 절 링크를 단다.
- **심볼**: `Assets/`로 설치된 SDK면 SDK 타입이 있는지 검사하고 `PS_SDK_<제공사>` 심볼을 넣고 빼는 버튼을 준다.

**비밀 값**

- 테스트 ID와 공개돼도 되는 앱 ID는 설정 에셋에 저장해 커밋해도 된다.
- 비밀 값(Adjust 앱 토큰, 광고 SDK 키 등)은 입력란 옆에 "커밋 안 함"을 표시하고, `UserSettings/`처럼 커밋되지 않는 곳에 저장한다. CI는 Jenkins Credentials로 같은 값을 넣는다(11장).

### 5.5 스레드와 앱 수명

- SDK 콜백은 메인 스레드가 아닐 수 있다. 어댑터는 콜백을 받으면 메인 스레드로 넘긴 뒤 이벤트를 내보낸다. 게임 코드가 받는 모든 이벤트와 `Awaitable` 완료는 메인 스레드다.
- 앱 일시정지와 복귀(`OnApplicationPause`, `OnApplicationFocus`), Steam 오버레이 열림과 닫힘을 `ILifecycleSource` 하나로 모은다. 로그인 창, 광고, 결제 창 때문에 백그라운드로 갔다 오는 동안 진행 중인 요청을 실패로 판정하지 않는다.
  - 구현(2026-11-24): `AppLifecycle`(공통). 멈춤을 이유별로 모으고(`SetPaused(reason, bool)`, 앱은 `"app"`), 멈춘 시간을 뺀 시계 `ActiveSeconds`를 준다. 모든 시간 제한의 기본 지연 `AwaitableUtil.RealtimeDelay`가 이 시계를 써서, 광고를 띄운 채 홈 화면에 10분 있다 와도 닫힘 감시(300초)나 서버 요청(10초)이 바로 시간 초과되지 않는다. 복귀 프레임에 `OnApplicationPause(false)`보다 먼저 이어져도 시계가 멈춘 시점에 고정돼 있어 안전하다. Steam 오버레이는 M3에서 `SetPaused("steam-overlay", …)`로 알린다.
  - 광고 중 게임 일시정지와 오디오 정지는 만들지 않는다. Android의 AdMob·Yandex 전면·보상 광고는 별도 Activity로 떠서 Unity가 스스로 멈춘다(게임 루프와 오디오). iOS는 범위 밖이다. `OnApplicationFocus`(창 포커스만 잃음, 데스크톱 Alt+Tab)는 멈춤으로 보지 않는다.
- WebGL에는 스레드가 없다. `Task.Run`, 스레드 풀, 블로킹 대기를 쓰지 않는다.

### 5.6 이벤트 매핑

analytics 패키지가 맡는다.

- 게임은 공통 이벤트 이름만 쓴다(`purchase_completed`, `ad_reward_granted`, `stage_cleared` 등). 이름과 파라미터는 `AnalyticsSchema` 에셋 하나에 정의한다.
- 제공사별 매핑: Firebase는 이름 규칙(영문 소문자, 길이 제한)에 맞춘 이름, Adjust는 대시보드에서 발급한 이벤트 토큰. 매핑이 없는 이벤트는 그 제공사로 보내지 않고 개발 빌드에서 경고한다.
- 스키마에 없는 이름을 `Track`에 넘기면 개발 빌드에서 오류 로그, 출시 빌드에서 무시한다. EditMode 테스트가 스키마와 매핑 표의 누락을 검사한다.
- ads, purchase 패키지는 analytics 패키지를 참조하지 않는다. 광고, 결제 결과는 공통 패키지의 이벤트 통로로 내보내고, analytics 패키지가 설치돼 있으면 그것을 받아 기록한다.

**구현에서 정한 것 (1단계, 2026-11-23)**

| 항목 | 처리 |
|---|---|
| 스키마 | 코드(`AnalyticsSchema.Define`) 또는 에셋(`AnalyticsSchemaAsset`). 파라미터 타입 String, Int, Float(정수도 받음), Bool과 필수 여부. 이름이 없거나 필수 누락, 타입 불일치, 모르는 파라미터면 어떤 제공사로도 보내지 않는다 |
| 매핑 | 제공사가 `EventMapping`을 준다: 그대로(Firebase, fake), 그대로·일부 제외, 토큰 표(Adjust). 이름 규칙은 `IEventNameRule`(Firebase: 영문자 시작, 영문자·숫자·밑줄, 40자, `firebase_`·`google_`·`ga_` 금지). `CheckMappings()`가 제공사마다 누락과 규칙 위반을 돌려준다 |
| 공통 이벤트 통로 | 공통 패키지 `PlatformEvents.Emit`. 광고(`ad_reward_granted`, 서버 지급 확인 때), 결제(`purchase_completed`, 이번에 지급을 확인한 거래만), 계정(`login`)이 내보낸다. 분석은 게임 스키마에 있는 이름만 기록한다(`AddPlatformEvents()`로 넣는다). 받는 쪽 예외는 내보낸 쪽 흐름을 멈추지 않는다 |
| 서비스 재생성 | `PlatformServices.Build`가 버리는 서비스 중 `IDisposable`을 정리해 이벤트 통로와 사용자 변경 구독을 푼다. 시나리오 적용처럼 서비스를 다시 만들어도 두 번 기록하지 않는다 |

### 5.7 순수 로직 계층

조합 규칙과 초기화 순서(공통), 우선순위 선택과 보상 대기열(ads), 미지급 대기열과 폴링 정책과 결제 상태 전이(purchase), 이벤트 매핑 검사(analytics), 저장 충돌 규칙(cloudsave)은 각 패키지의 `Runtime/Core`(엔진 참조 없음)에 둔다.

- 시간은 `IClock`으로 주입한다. 비동기를 쓰지 않고, 호출할 때마다 상태와 "다음에 할 일"을 돌려주는 상태 머신으로 만든다. 그래서 지연과 타임아웃 시나리오를 실제로 기다리지 않고 테스트한다.
- `Tests.Headless`에서 Unity 없이 실행한다. 이전 패키지(MVVM, Stat, RedDot)와 같은 방식이다.

---

## 6. 기능별 동작 규칙

### 6.1 계정 (auth)

| 플랫폼 | 제공사 | 규칙 |
|---|---|---|
| Android | `firebase` (익명 로그인, Google 계정 연결은 선택) | 로그인 창이 떠서 앱이 백그라운드로 가도 요청을 유지한다 |
| Steam | `steam` | Steam 클라이언트가 꺼져 있거나 로그인 안 됐으면 초기화 실패와 안내. 서버 검증용 인증 티켓을 얻어 `FakeBackend`에 넘긴다. 실제 Steam Web API 검증은 퍼블리셔 키가 없어 하지 않는다 |
| WebGL | `firebase-web` (익명, Google 팝업은 선택) | 브라우저는 사용자 클릭 안에서 연 팝업만 허용한다. Unity 입력 처리는 그 문맥 밖이라 팝업이 막힐 수 있다. 버튼 클릭을 JS 쪽에서 받아 여는 방식을 시험한다 `[확인]` |

- 로그인 성공 뒤 서버 검증 단계를 반드시 거친다: SDK가 준 토큰 → `FakeBackend.VerifyLogin` → 게임 사용자 ID → `IPlayerContext`. 실무의 "SDK 확인 뒤 서버 검증" 구조와 같다.

**구현에서 정한 것 (1단계, 2026-11-23)**

| 상황 | 처리 |
|---|---|
| 초기화 | 제공사 초기화 뒤 창 없는 로그인을 한 번 한다(지난 로그인 복원, 익명, Steam 자동). 창이 필요하면(`INTERACTION_REQUIRED`) 로그아웃 상태로 두고 초기화는 성공. `PlatformAuth.Configure(..., autoSignIn: false)`로 끈다 |
| 로그인 창 닫음 | `Cancelled`. 서버 검증 요청 없음 |
| 토큰 만료 | 서버가 `TOKEN_EXPIRED`면 새 토큰으로 한 번만 다시 보낸다 |
| 서버에 닿지 않음 | 한 번 다시 보낸다(응답 유실도 제한 시간 10초 뒤 같은 처리). 그래도 안 되면 같은 계정의 만료 전 세션으로 오프라인 이어 쓰기(`IsOffline`). 세션이 없거나 만료됐으면 로그아웃 상태 |
| 서버 거절(위조 토큰, 정지) | 현재 로그인과 저장 세션을 지운다. 오프라인 이어 쓰기에도 쓰지 않는다 |
| 계정 바뀜 | SDK 사용자가 저장 세션과 다르면 세션을 쓰지 않고 새로 확인한다. 오프라인이어도 다른 계정 세션으로 이어 쓰지 않는다 |
| 로그인 중 로그아웃 | 세대 번호로 늦은 결과를 버리고 `Cancelled` |
| 로그인 중 다시 로그인 | `NotReady` |
| 자동 로그인 중 로그아웃 | 제공사 초기화가 끝났으면 받는다. 자동 로그인은 취소되고 초기화는 성공 |
| 자동 로그인 실패 사유 | `LastSignInError`에 남긴다(정지 안내 등). 성공하면 지운다 |
| 직접 로그아웃 | 저장소에 로그아웃 표시를 남겨 다음 실행에서 자동 로그인하지 않는다. 다시 로그인하면 지운다 |
| 제한 시간 | 창 있는 로그인은 없음(앱이 백그라운드에 가도 요청 유지), 창 없는 로그인 15초, 서버 검증 10초 |
| 사용자 ID 전달 | 로그인, 로그아웃, 오프라인 이어 쓰기 때 `PlatformServices.Player.SetPlayerId`. 광고·결제는 계정 패키지를 참조하지 않고 이 값을 읽는다 |

### 6.2 분석과 어트리뷰션 (analytics)

- 수집 동의 전에는 어떤 제공사에도 이벤트를 보내지 않는다. 동의 전 이벤트는 버린다(보관했다 보내지 않는다).
- 한 번의 `Track`이 프로필에 등록된 모든 분석 제공사로 간다(5.3 동시 전송).
- Steam은 데스크톱용 Firebase Analytics가 없다 `[확인]`. `local-log` 제공사로 대신하고, 이 사실을 README에 적는다.
- Adjust는 sandbox 환경에서만 보낸다. 출시 빌드 설정으로도 production을 쓰지 않는다.

**구현에서 정한 것 (1단계, 2026-11-23)**

| 상황 | 처리 |
|---|---|
| 동의 전(Unknown), 거절(Denied) | 버리고 수를 센다(`DroppedCount`). 동의 뒤에 다시 보내지 않는다. SDK 자체 수집도 끈다. 동의 상태는 파일에 저장해 다음 실행에도 남는다 |
| 제공사 하나 전송 실패 | 그 제공사만 Failed, 나머지는 Sent. 결과는 `TrackAsync`의 제공사별 보고 |
| 제공사 하나 응답 없음 | 전송 제한 시간 5초 뒤 그 제공사만 Network 실패 |
| 제공사 하나 초기화 실패 | 성공한 제공사로만 보낸다. 모두 실패하면 서비스 실패 |
| 매핑 없는 이벤트 | 그 제공사로 보내지 않는다. 개발 빌드 경고는 이벤트·제공사마다 한 번 |
| 사용자 ID | `PlatformServices.Player` 변경(로그인, 계정 바뀜, 로그아웃)을 모든 제공사에 넘긴다 |
| 분석 초기화 전에 나간 공통 이벤트 | 공통 이벤트 대기열에서 받아 기록한다(자동 로그인의 `login`). 동의 전이면 다른 이벤트처럼 버린다 (2단계) |
| 동의 질문 시점 | 게임이 서비스 초기화 전에 묻는다. 로비 게임은 Boot의 로그인 전에 묻고, 답은 저장돼 다시 묻지 않는다 (2단계) |
| Steam(Windows) | `local-log`가 JSON Lines 파일로 남긴다. 크기를 넘으면 `.1`로 옮기고 새로 쓴다. 쓰기 실패는 그 제공사만 실패 (2단계) |
| 디버그 화면 | 전송 결과 알림 `Tracked`로 제공사마다 결과를 본다(버림, 거절, 공통 이벤트 포함) (2단계) |

### 6.3 보상형 광고 (ads)

| 플랫폼 | 제공사 |
|---|---|
| Android | `admob`, `yandex` 중 하나 또는 여러 개 (Yandex는 에디터에서 빠진다) |
| Steam, WebGL | 없음. `IsSupported == false`, 샘플 UI에서 광고 버튼 숨김 |

**광고 위치(placement)**

- 게임은 공통 이름(`reward_daily`, `reward_revive` 등)으로 광고를 요청한다. 제공사별 실제 광고 단위 ID는 프로필에서 위치마다 매핑한다.
- 어떤 위치에 매핑이 없는 제공사는 그 위치에서만 건너뛴다.

**여러 제공사를 함께 쓸 때 (우선순위 대체)**

- 초기화: 등록된 모든 광고 제공사를 병렬로 초기화한다. 하나가 실패해도 나머지로 계속한다.
- 불러오기: 위치마다 제공사별로 하나씩 미리 불러 둔다. 표시하거나 실패한 제공사는 다시 불러온다.
- 준비 여부: 어느 제공사든 하나라도 준비되면 준비됨이다.
- 표시: 우선순위 순서로 준비된 첫 제공사로 표시한다. 그 제공사가 표시에 실패하면 같은 요청 안에서 다음 준비된 제공사로 넘긴다. 모두 실패하면 `Sdk` 오류(마지막 제공사의 원문 코드와 시도한 제공사 목록 포함).
- 결과에 표시한 제공사 ID를 담는다. 시청 ID는 `제공사 ID + SDK 거래 값`으로 만들어 서버 중복 지급 방지 키로 쓴다.
- 분석 이벤트 `ad_reward_granted`에 `ad_provider` 파라미터를 붙인다.
- 제공사 하나만 등록하면 대체 없이 그 제공사만 쓴다. 같은 코드 경로를 탄다.

**주의 (매뉴얼 "함께 쓸 때"에 싣는다)**

- AdMob 같은 광고 SDK는 대부분 자체 미디에이션 플랫폼이다. 이 패키지의 우선순위 대체는 클라이언트에서 SDK를 고르는 것이고 SDK 내부 미디에이션을 대신하지 않는다. 실무에서는 미디에이션 SDK 하나를 쓰는 것이 기본이고, 다중 등록은 SDK 교체 기간의 대체나 비교 용도로 안내한다.
- 한 미디에이션 SDK 안의 네트워크 어댑터와 다른 SDK를 함께 설치하면(예: 다른 미디에이션 SDK의 AdMob 어댑터와 Google Mobile Ads 직접 설치) Android 라이브러리 중복이나 버전 충돌이 날 수 있다. 실제로 겪은 조합과 해결을 매뉴얼에 적는다.

**동작 규칙**

| 상황 | 기대 동작 |
|---|---|
| 광고 준비 전 버튼 | 버튼 비활성, 불러오기 진행 |
| 끝까지 시청 | `FakeBackend.GrantAdReward(광고위치, 시청ID)` 요청, 서버 성공 뒤에만 보상 표시 |
| 중간에 닫음 | 보상 없음, 안내 없음. 다음 제공사로 넘기지 않는다 |
| 우선순위 1번 미준비, 2번 준비 | 2번으로 표시 |
| 1번 표시 실패 | 같은 요청에서 다음 준비된 제공사로 표시. 1번은 다시 불러온다 |
| 모든 제공사 표시 실패 | `Sdk` 오류, 모두 다시 불러온다 |
| 시청 완료 뒤 보상 요청 응답 없음 | 대기열에 남겨 재요청. 같은 시청ID는 서버가 한 번만 지급 |
| 광고 표시 중 앱 일시정지와 복귀 | 시청 결과를 그대로 처리 |

- 광고 중에는 게임 오디오를 멈추고 시간 흐름(방치 보상 계산)은 유지한다.

**엣지케이스 처리 규칙** (2026-11-22 구현)

| 상황 | 처리 | 값 |
|---|---|---|
| 불러오기 콜백이 안 옴 | 제공사별 시간 제한 뒤 `Network` 오류, 다른 제공사는 계속 | `AdsModule.LoadTimeoutSeconds` 30초 |
| 같은 제공사·위치 동시 불러오기 | 진행 중이면 다시 걸지 않는다 | |
| 표시 중 표시 호출 | `NotReady`("being shown")로 거절, 두 번째 광고를 띄우지 않는다 | |
| 불러온 광고 만료 | 표시 요청 때 준비되지 않은 제공사를 다시 불러 둔다. 이번 요청은 시작 때 준비돼 있던 제공사만 고른다 | |
| 보상 콜백이 닫힘보다 늦음 | 닫힌 뒤 허용 시간 안에 오면 `Completed` | `RewardedShowTracker.RewardGraceSeconds` 0.5초 |
| 닫힘 콜백이 안 옴 | 감시 시간 뒤 보상을 받았으면 `Completed`, 아니면 `Sdk`(`CLOSE_TIMEOUT`) | `RewardedShowTracker.CloseTimeoutSeconds` 300초 |
| SDK 콜백이 다른 스레드 | `MainThread.Post`로 넘긴 뒤 처리 | |
| SDK 시청 값이 고유하지 않음 | 시청 ID = `제공사:SDK값:클라이언트 고유값` | AdMob 에디터 대체 광고는 응답 ID가 항상 같음(확인함) |
| 보상 지급 | 요청을 디스크에 먼저 저장 → 서버 요청 → 확인된 것만 삭제 (`AdRewardClaimer`) | `persistentDataPath/platform-services/ad-reward-claims.txt` |
| 지급 응답 없음 | 같은 시청 ID로 자동 재시도, 다 쓰면 `Pending`과 대기열 유지 | 요청 시간 제한 10초, 자동 3회, 대기 2초·4초 (최대 30초) |
| 서버 거절(한도 등) | `Backend` 오류, 대기열에서 삭제, 재시도 안 함 | |
| 앱 재시작 | 로그인할 때 남은 요청을 스스로 다시 보내고 지급 확인마다 `Granted` 알림 | `ConfigureRewards(…, autoProcessPending)`, 기본 켬. 이미 로그인한 뒤 연결하면 다음 프레임(구독할 틈) |
| 사용자 ID 없음 | `NotReady`, 서버에 보내지 않음 | |

- 알려진 한계: 허용 시간(0.5초)보다 늦게 온 보상 콜백은 받지 않고 `Closed`로 처리한다. 값은 조정할 수 있다.
- 광고 동의(UMP)는 하지 않는다(1.1). 광고 중 백그라운드 시간은 시간 제한에서 뺀다(5.5, 2026-11-24). 오디오 정지는 하지 않기로 했다(5.5).

**엣지케이스 확인 방법**

| 계층 | 도구 | 확인한 것 |
|---|---|---|
| 순수 로직 (EditMode) | `RewardClaimQueueTests`, `AdPriorityTests` | 대기열 중복, 대기 시간, 재시도 소진, 거절, 저장·복원, 시청 ID 고유 |
| fake 제공사 (EditMode, 즉시 지연) | `AdServiceTests` | 불러오기 콜백 누락, 표시 중복, 만료, 시청 값 고정, 닫힘 누락 |
| fake 제공사 (PlayMode, 실제 시간) | `AdTimingPlayModeTests` | 늦은 보상(허용 안/밖), 다른 스레드 콜백, 실제 시간 제한, 닫힘 누락 감시 |
| 가짜 서버 (EditMode) | `AdRewardClaimerTests` (`testing` 패키지) | 응답 유실 후 재시도 "이미 지급됨", 처리 전 실패, 재시도 소진 → Pending → 재처리, 거절, 앱 재시작, 저장 후 전송 |
| 샘플 씬 | `PlatformServicesTest` 광고 창의 엣지케이스 시나리오 20개 (`AdEdgeCaseScenarios`) | 버튼 하나로 fake 제공사·가짜 서버·시간 값을 그 상황으로 바꾸고, 순서와 기대 결과를 화면에 보여 준다. 보조 동작: 표시 2번 연속, 광고 만료, 대기 보상 재요청, 앱 재시작 흉내. 시연과 촬영용 (모의 실패) |
| 실제 SDK | AdMob 에디터 대체 광고, BlueStacks | 완료·닫음, 테스트 광고 표시(AdMob, Yandex). 콜백 순서·누락은 실제 SDK로 재현할 수 없어 모의 실패로만 확인 |
| 실제 SDK 교차 검증 | 샘플 씬 광고 창의 "1·2순위 실패시키기", "순서 바꾸기" (`RealSdkCrossCheck`, `IAdUnitDebugOverride`, `IAdService.GetProviderStatuses`) | 실제 SDK 제공사의 광고 단위 ID를 실행 중에만(개발 빌드) 존재하지 않는 값으로 바꿔 **실제 SDK가 돌려준 불러오기 오류**로 다른 제공사에 대체되는지 본다. 제공사별 준비 상태를 화면에 표시한다. 표시 단계 실패는 실제 SDK로 만들 수 없다. **BlueStacks 확인함 (2026-11-22)**: 순서 바꾸기, 1순위 실패 → 2순위 표시(양방향), 1순위 AdMob 재로드 중 Yandex 자연 대체 |

### 6.4 결제 (purchase)

**공통 규칙** (실무 Gamebase 구조를 다시 구현하되, 실무에서 확인하지 못한 영속화를 추가)

- 스토어 결제 성공과 게임 지급은 다른 상태다. 결제 결과(영수증, 거래 ID)를 **디스크에 먼저 저장**한 뒤 지급을 요청한다. 서버가 지급을 확인한 건만 지운다.
- 지급 요청은 대기열에서 한 건씩. 응답이 없으면 자동 재시도 3회, 그래도 실패하면 유저가 재시도나 나중에 선택. 앱이 꺼져도 다음 초기화 때 디스크 대기열과 스토어 미소비 목록을 합쳐 같은 지급 경로로 넣는다.
- 복구는 정상 구매와 같은 경로를 탄다. 별도 분기를 만들지 않는다.
- 중복 지급 방지는 서버 책임이다. `FakeBackend`는 거래 ID로 한 번만 지급하고, 같은 요청이 다시 오면 "이미 지급됨"과 지급 내역을 돌려준다. 클라이언트는 이 응답을 성공으로 처리하고 대기열에서 지운다.
- 한정 상품: `FakeBackend`가 주문을 만드는 시점에 남은 수량을 검사한다. 클라이언트 버튼 막기는 보조 수단이다.
- 구매 버튼 재입력 제한 1초. 결제 중에는 입력만 막고 게임 시간은 흐른다.

**구현에서 정한 것** (2026-11-23, `PurchaseService`, `PurchaseGrantQueue`)

| 상황 | 처리 |
|---|---|
| 서버 주문 실패, 품절 | 스토어 결제를 시작하지 않는다(돈이 나가지 않음) |
| 결제 취소 | `Cancelled`, 대기열에 넣지 않는다 |
| 지급 확인 전 | 스토어 구매 확정을 하지 않는다. 대기열에 `Granted == false`로 남는다 |
| 서버 거절(영수증 검증 실패) | 지급도 구매 확정도 하지 않고 대기열에서 뺀다. 스토어가 미확정 결제를 환불 처리하게 둔다 |
| 지급은 됐는데 구매 확정 실패 | 게임에는 성공으로 돌려준다. 대기열에 `Granted == true`로 남겨 다음 복구 때 구매 확정만 다시 한다(재지급 요청 없음) |
| 복구 | 스토어의 미확정 목록 중 대기열에 없는 것을 더한 뒤(저장 전에 앱이 꺼진 경우), 정상 구매와 같은 `CompleteAsync`로 처리한다. 지금 구매 흐름이 처리 중인 거래는 건너뛴다 |
| 영수증 저장 | 영수증(JSON 등)이 탭·줄바꿈을 담을 수 있어 대기열의 문자열은 Base64로 저장한다 |
| 한정 상품 수량 | 주문 생성 때 확보한다. 결제를 취소한 주문의 수량 반환은 아직 없다(실제 서버라면 주문 만료로 반환) |

**플랫폼별 흐름**

| 플랫폼 | 제공사 | 흐름 |
|---|---|---|
| Android, 에디터 | `unity-iap` | 스토어 결제 → 영수증 콜백 → 디스크 저장 → 지급 요청 → 확인 뒤 구매 확정(Confirm). 에디터는 테스트 스토어 |
| Steam | `steam-sim` | 서버가 주문 생성 → 오버레이에 결제 승인 표시(흉내) → 승인 콜백 → 서버가 결제 확정 → 지급. 실제 Steam 결제 API는 퍼블리셔 키가 필요해 쓰지 않는다. 오버레이가 열린 동안 게임 입력 정지 처리는 실제 오버레이로 시험한다 |
| WebGL | `web-sim` | 서버가 주문 생성 → 새 탭에 결제 페이지(정적 HTML) → **앱은 결과를 받지 못한다** → 서버에 주문 상태를 폴링 → 확인되면 지급하고 대기 해제 |

- `steam-sim`은 만들지 않는다(2026-11-24 결정). Steam은 로그인, 업적, Steam Cloud, 오버레이만 다룬다.

**웹 결제 흉내 구현에서 정한 것** (2026-11-24, `WebSimPurchaseProvider`, `WebPaymentSim`)

| 상황 | 처리 |
|---|---|
| 결제 페이지와 결제사 | `WebPaymentSim`이 흉내 낸다. 시각을 넘겨받아 상태를 바꾼다(정한 시각에 결제, 닫힘, 탭 복귀). 서비스를 다시 만들어도 주문은 남는다 |
| 결제하고 탭으로 돌아옴 | 돌아온 즉시 한 번 조회(`PollingSchedule.OnResumed`). 탭 복귀는 0.25초마다 확인한다 |
| 돌아오지 않음 | 폴링 일정대로 조회(2, 5, 9.5, 16.25, 26.25초 …) |
| 결제하지 않고 닫음 | 돌아온 즉시 조회해 `Cancelled` |
| 최대 대기(120초) 초과 | `Pending`(`WEB_TIMEOUT`). 대기열에는 넣지 않는다(결제 결과가 없어 거래 ID가 없다). 결제사 주문이 남아, 늦게 결제되면 복구가 미확정 목록(`GetUnconfirmedAsync`)에서 찾아 지급 |
| 주문 ID 없음 | 결제 페이지를 열지 않고 `Backend` |
| 거래 ID | `web-` + 서버 주문 ID. 영수증에 거래 ID와 주문 ID를 넣는다 |

**WebGL 폴링 정책** (초기값, 구현하며 조정하고 기록한다)

- 2초 간격으로 시작해 1.5배씩 늘리되 최대 10초. 탭이 다시 활성화되면 즉시 한 번 조회.
- 최대 대기 120초. 넘으면 대기를 풀고 "결제 확인 중, 확인되면 지급된다"를 안내한다. 주문은 대기열에 남기고 다음 실행 때 다시 조회한다.
- 같은 결제 페이지를 여러 번 열어 한정 상품을 동시에 결제하는 경우를 시나리오로 재현하고, 서버 수량 검사로 막히는지 확인한다.

### 6.5 저장 (cloudsave)

| 플랫폼 | 제공사 | 규칙 |
|---|---|---|
| Android | `local-file` | 클라우드 없음 (Firebase 저장소는 범위 밖) |
| Steam | `steam-cloud` `[확인: AppID 480에서 쓸 수 있는지. 안 되면 local-file과 충돌 규칙 테스트만]` | 로컬과 클라우드 중 저장 버전이 높은 쪽. 같은 버전에 내용이 다르면 유저에게 선택 |
| WebGL | `local-file` (`persistentDataPath`, IndexedDB) | 저장 뒤 브라우저 저장소 동기화가 필요한지 확인하고, 필요하면 jslib로 동기화 `[확인: Unity 6 기본 동작]` |

- 저장 파일에는 형식 버전을 넣는다. 이전 형식을 읽으면 변환하고, 미래 형식(더 높은 버전)은 읽지 않고 안내한다.
- 저장 구현은 범위가 넘치면 가장 먼저 줄인다(13장).

**구현에서 정한 것 (1단계, 2026-11-23)**

| 상황 | 처리 |
|---|---|
| 저장 위치 | 항상 기기 사본에 먼저 쓴다(`persistentDataPath/PlatformServices/cloudsave/<사용자>/<슬롯>.sav`). 클라우드 제공사면 이어서 올린다. `local-file`은 사본만 쓴다 |
| 쓰는 중 앱 종료 | 임시 파일에 쓴 뒤 바꿔 끼운다. 이전 파일은 `.bak`. 본 파일이 깨지면(체크섬 불일치) 백업을 읽고 본 파일을 고친다 |
| 사본·백업 모두 깨짐 | 클라우드 사본을 쓰고 기기 사본을 다시 만든다. 클라우드도 없으면 `SAVE_CORRUPT` |
| 오프라인 저장, 업로드 실패 | 사본에만 저장하고 업로드 대기로 표시한다. 다음 초기화(`OnReady`)와 `SyncAsync` 때 다시 올린다 |
| 클라우드 응답 없음 | 제한 시간 10초 뒤 오프라인과 같다 |
| 다른 기기가 더 새로 저장 | 불러오기는 클라우드를 쓰고 사본을 바꾼다. 저장은 덮어쓰지 않고 `SAVE_CONFLICT`(NotReady)로 실패한다. 동기화도 그 슬롯은 올리지 않는다 |
| 같은 저장 버전에 다른 내용 | `ConflictHandler`로 묻는다. 이 기기를 고르면 새 버전으로 다시 올려 다음에 또 묻지 않는다. 물을 곳이 없으면 나중에 저장한 쪽 |
| 다른 계정 | 사본은 사용자별 폴더. 저장에 적힌 사용자 ID가 다르면 클라우드 사본도 없는 것으로 본다 |
| 형식 | 이전 형식은 한 단계씩 변환해 돌려주고 다음 저장 때 현재 형식으로 쓴다. 미래 형식은 `SAVE_FUTURE_FORMAT`(NotSupported) |
| 동시 호출 | 같은 서비스의 저장 작업은 한 번에 하나씩 |
| 기기 ID | 처음 실행 때 만든 무작위 값(PlayerPrefs). 기기 고유 ID를 쓰지 않는다 |
| WebGL | Unity 6은 `persistentDataPath` 쓰기 뒤 IndexedDB 동기화를 스스로 한다. 새로고침 유지는 WebGL 빌드(M2)에서 확인 |

### 6.6 업적 (achievements)

| 플랫폼 | 제공사 | 규칙 |
|---|---|---|
| Steam | `steam` | AppID 480에 정의된 업적으로 달성과 초기화를 시험한다 `[확인: 480의 업적 목록]` |
| Android, WebGL | 없음 | `IsSupported == false`. GPGS 업적은 매뉴얼에 확장 예로만 적는다 |

**구현에서 정한 것 (1단계, 2026-11-23)**

| 상황 | 처리 |
|---|---|
| 기록 규칙 | 진행도는 줄지 않고 목표에서 멈춘다. 달성은 한 번. 이미 달성이면 아무것도 하지 않고 성공 |
| 정의 | 공통 ID, 목표, 플랫폼 이름(Steam API 이름). 정의에 없는 업적은 `ACH_UNKNOWN` |
| 오프라인, 반영 실패, 응답 없음(10초) | 기기 기록에 남기고 반영 대기로 둔다. 다음 초기화(`OnReady`)와 `SyncAsync` 때 다시 보낸다 |
| 달성 알림 | 이 기기에서 달성한 순간 한 번(`Unlocked`, 공통 이벤트 `achievement_unlocked`). 반영이 나중이어도 알림은 다시 하지 않는다 |
| 다른 기기 달성 | 초기화 때 플랫폼 상태를 받아 높은 쪽을 남긴다. 받은 달성은 알리지 않는다 |
| 계정 | 기록은 사용자별. 사용자가 바뀌면 그 사용자의 기록을 읽고 플랫폼 상태를 다시 받는다 |
| 초기화(개발용) | 개발 빌드에서만 `ResetAllAsync` |

### 6.7 리소스 (content)

로비 데모의 Addressables 원격 콘텐츠 흐름(Boot 시작 패치, 챕터 들어갈 때 다운로드, 화면 단위 리소스 소유)을 카테고리로 옮겼다(2026-11-25). 빌드, CCD 업로드, CI는 에디터 도구 `com.frenil.addressables-delivery`가 계속 맡는다.

| 플랫폼 | 제공사 | 규칙 |
|---|---|---|
| 전체 | `addressables` | 원격 카탈로그 확인과 갱신, 라벨 다운로드, 로드. 프로젝트에 적용(Delivery)이 시작 때 자동 카탈로그 갱신을 끈다 |
| 에디터, 개발 | `fake` | 기본은 실제 Addressables 통과. 시나리오: 최신, 업데이트 있음, 오프라인(받아 둠, 첫 실행), 다운로드 끊김, 로드 실패와 지연 |

| 상황 | 처리 |
|---|---|
| 시작 확인 | `CheckAsync`: 카탈로그 확인과 갱신 → 시작 라벨(`PlatformContent.Configure`)의 남은 크기. 서버에 닿지 않으면 Network |
| 오프라인 시작 | `HasCachedAsync`: 시작 라벨을 다 받아 두었으면 true. 게임은 "저장된 콘텐츠로 시작"으로 들어간다 |
| 다운로드 | 진행률은 받은 바이트 기준. 끊기면 Network이고 다시 부르면 받은 번들은 건너뛴다. 끝까지 받으면 `Downloaded`와 공통 이벤트 `content_downloaded`(label, provider, bytes) |
| CCD 배지 | 카탈로그 확인 앞뒤를 `IContentCatalogGuard`로 감싼다. 확인이 실패하면 받아 둔 카탈로그에 맞게 되돌린다 |
| 로드와 반환 | `LoadAsync<T>`는 핸들 하나(Release 한 번). `CreateHandleSet(owner)`는 화면 하나의 묶음(Dispose 한 번). 반환된 뒤 도착한 결과는 바로 반환하고 null |
| 보유 수 | `ContentCounters`: 보유 리소스, 인스턴스, 누적 로드, 늦은 결과 반환. 반복 뒤 시작 값으로 돌아오는지 본다 |
| 흉내 실패 | fake가 만든 실패는 `SdkCode == SIMULATED`. 실제 장애와 구분해 기록한다 |

---

## 7. 가짜 구현과 시나리오

- 카테고리마다 `fake` 제공사가 카테고리 패키지 안(`Providers/Fake/`)에 있다. 실제 제공사와 같은 기반 클래스를 쓰고, 지연, 콜백 누락, 다른 스레드 콜백, 실패를 주입할 수 있다.
- 광고는 `fake` 제공사를 여러 개(`fake-a`, `fake-b`) 등록할 수 있어 다중 제공사 대체를 SDK 없이 시험한다.
- `com.frenil.platform-services.testing`은 `FakeBackend`, 시나리오 주입, 디버그 패널을 준다. 카테고리별 서버 기능(광고 보상, 결제 지급 등)은 `Runtime/<카테고리>/` asmdef에 두고, 해당 카테고리 패키지가 설치됐을 때만 컴파일한다(4.3과 같은 `versionDefines` 방식).

### 7.1 FakeBackend

프로세스 안에서 도는 가짜 서버. 로그인 검증, 주문 생성, 결제 확정, 지급, 광고 보상 지급, 수량 관리를 한다. 상태는 디스크에 저장해 앱 재시작 시나리오를 재현한다.

- 거래 ID와 시청 ID로 중복 지급을 막는다(멱등).
- 응답 지연, 응답 유실(처리는 하고 응답만 안 줌), 처리 전 실패를 주입할 수 있다.

### 7.2 시나리오 주입

| 시나리오 | 주입 위치 |
|---|---|
| 응답 지연 n초 | FakeBackend, fake 제공사 |
| 지급은 됐는데 응답 유실 | FakeBackend |
| SDK 콜백 누락 | fake 제공사 |
| 결제 성공 직후 앱 종료 | fake 제공사와 디스크 대기열 (PlayMode에서 서비스 재생성으로 재현) |
| 결과를 돌려주지 않는 웹 결제 | `web-sim` 제공사의 가짜 결제 페이지 |
| 한정 상품 동시 결제 | FakeBackend |
| 광고 중도 닫음, 표시 실패 | fake 광고 제공사 |
| 광고 제공사 하나만 실패 | `fake-a` 실패, `fake-b` 정상 |
| 분석 제공사 하나만 실패 | fake 분석 제공사 둘 중 하나 실패 |
| 로그인 중 앱 백그라운드 | 수명 이벤트 주입 |
| 오프라인 시작 | 네트워크 상태 주입 |

- 개발 빌드에는 디버그 패널을 넣어 카테고리별 제공사 교체와 시나리오를 고르고 실행 결과를 화면에 남긴다. 촬영과 시연에 쓴다.
  - 광고: 샘플 씬 광고 창의 시나리오 목록으로 구현함 (2026-11-22). 시나리오를 적용할 때마다 서비스를 다시 만들고, 초기화 전에 fake 제공사를 설정해 초기화 실패까지 재현한다. 제공사 교체는 아직 설정 창에서 한다.
- **모의 실패로 확인한 것과 실제 SDK, 실제 기기에서 확인한 것은 결과 기록에서 따로 적는다.** (Lobby Flow와 같은 원칙)

---

## 8. 검증 시나리오

| 상황 | 기대 동작 | 확인 방법 |
|---|---|---|
| 결제 성공 후 지급 응답 유실 | 재요청에 서버가 "이미 지급됨"으로 답하고 한 번만 지급된다 | EditMode 확인함 (`PurchaseFlowTests`), PlayMode |
| 결제 성공 직후 앱 종료 | 재시작 뒤 복구에서 같은 경로로 지급된다 | EditMode 확인함 (서비스 재생성, 디스크·가짜 스토어 유지), PlayMode |
| 자동 재시도 3회 실패 | `Pending`, 대기열 유지. 복구(재시도)하면 횟수 초기화 후 지급 | EditMode 확인함. 유저 선택 팝업은 테스트 씬에서 |
| 지급 뒤 구매 확정 실패 | 재지급 없이 다음 복구 때 구매 확정만 | EditMode 확인함 |
| 영수증 검증 실패 | 지급·구매 확정 안 함, 대기열에서 삭제 | EditMode 확인함 |
| 웹 결제, 결과 미반환 | 폴링으로 확인 뒤 지급, 대기 해제 | EditMode 확인함 (`PollingScheduleTests`, `WebSimPurchaseTests`: 탭 복귀, 돌아오지 않음, 늦은 결제, 닫음), 테스트 씬 확인함 (PlayMode, 복사본). WebGL 빌드는 M2 |
| 웹 결제, 120초 초과 | 안내 후 대기 해제, 다음 실행에 재조회로 지급 | EditMode 확인함 (120초, 재시작 뒤 자동 복구로 한 번만 지급), 테스트 씬 확인함 (최대 대기 10초로 줄여서). WebGL 빌드는 M2 |
| 지난 실행의 구매·광고 보상 | 게임 코드 없이 초기화(로그인) 때 다시 보내 지급 | EditMode 확인함 (`PurchaseFlowTests` 자동 복구 2개, `AdRewardClaimerTests` 자동 재전송 2개), 테스트 씬·로비 스모크 |
| 광고를 띄운 채 오래 백그라운드 | 멈춘 시간을 시간 제한에 세지 않는다 | EditMode 확인함 (`PauseClockTests`). 실기기 확인은 아직 |
| 한정 상품 동시 결제 | 수량을 넘는 주문은 서버에서 거절, 품절이면 스토어 결제 안 함 | EditMode 확인함 |
| 광고 시청 완료 후 보상 응답 유실 | 같은 시청 ID로 한 번만 지급 | Headless, PlayMode |
| 광고 1번 제공사 미준비 또는 표시 실패 | 2번 제공사로 표시, 결과에 2번 ID | Headless(우선순위 선택), PlayMode(fake-a, fake-b) |
| 광고 제공사 실제 조합 | AdMob과 Yandex를 함께 설치하고 빌드(확인함, 충돌 없음), 양방향 우선순위 대체까지 확인함 (BlueStacks: 순서 바꾸기, 1순위 실패시키기, AdMob 재로드 중 Yandex 자연 대체) | Android 실기기, BlueStacks |
| 광고 미지원 플랫폼 | 버튼 숨김, 호출해도 `NotSupported` | PlayMode, 각 플랫폼 빌드 |
| 동의 전 분석 이벤트 | 어떤 제공사로도 가지 않는다 | EditMode 확인함 (`AnalyticsFlowTests`), 테스트 씬 확인함 (PlayMode, 복사본) |
| 분석 제공사 하나 실패 | 나머지 제공사 전송은 계속 | EditMode 확인함 (전송 실패, 응답 없음, 초기화 실패), 테스트 씬 확인함 |
| 스키마에 없는 이벤트 | 개발 빌드 오류 로그 | EditMode 확인함 (스키마 검사, 매핑 누락, Firebase 이름 규칙), 테스트 씬 확인함 |
| 분석 초기화 전 공통 이벤트 | 자동 로그인의 `login`이 기록된다 | EditMode 확인함, 테스트 씬·로비 확인함 |
| 저장 쓰는 중 앱 종료, 파일 깨짐 | 백업을 읽고 본 파일을 고친다. 백업도 깨지면 클라우드 사본 | EditMode 확인함 (`CloudSaveFlowTests`), 테스트 씬 확인함 |
| 오프라인 저장 | 기기 사본에 저장, 다음 초기화나 동기화 때 업로드 | EditMode 확인함, 테스트 씬 확인함 |
| 다른 기기가 더 새로 저장 | 저장은 덮어쓰지 않고 `SAVE_CONFLICT`, 불러오기는 클라우드 | EditMode 확인함, 테스트 씬 확인함 |
| 같은 저장 버전에 다른 내용 | 유저가 고른다. 이 기기를 고르면 새 버전으로 다시 올림 | EditMode 확인함, 테스트 씬 확인함 |
| 미래 형식 저장 | 읽지 않고 `SAVE_FUTURE_FORMAT`, 이전 형식은 변환 | EditMode 확인함, 테스트 씬 확인함 |
| 오프라인 업적 달성 | 기기에서 달성(알림 한 번), 다음 실행이나 동기화 때 플랫폼 반영 | EditMode 확인함 (`AchievementTests`), 테스트 씬 확인함 |
| 다른 기기 업적 달성 | 초기화 때 합침, 알림 없음 | EditMode 확인함, 테스트 씬 확인함 |
| SDK 콜백이 메인 스레드 밖에서 옴 | 게임 이벤트는 메인 스레드에서 받는다 | PlayMode (fake 제공사가 다른 스레드에서 콜백) |
| 로그인 서버 검증 실패, 토큰 만료 | 위조·정지는 로그인과 세션 삭제, 만료는 새 토큰으로 한 번 재시도 | EditMode 확인함 (`AuthFlowTests`) |
| 오프라인 시작 | 같은 계정의 만료 전 세션이면 오프라인 이어 쓰기, 서버가 돌아오면 다시 확인 | EditMode 확인함, 테스트 씬 확인함 (PlayMode, 복사본) |
| 로그인 중 로그아웃, 계정 바뀜 | 늦은 결과 버림, 다른 계정 세션 안 씀 | EditMode 확인함 |
| Steam 클라이언트 꺼짐 | 초기화 실패 안내, 게임은 오프라인으로 계속 | Windows 빌드 실행 |
| Steam 오버레이 열림 | 게임 입력 정지, 닫히면 복귀 | Windows 빌드 실행 |
| WebGL 새로고침 후 저장 | 저장 내용 유지 | WebGL 빌드 |
| 카테고리 하나만 설치 | 빈 프로젝트에 공통과 ads만 설치해도 컴파일되고 fake로 광고 흐름이 돈다 | 빈 프로젝트 |
| 제공사 SDK 제거 | 해당 제공사 asmdef만 빠지고 나머지는 컴파일. 프로필에 남은 제공사는 경고 후 건너뜀. 설정 창에 미설치 표시 | 샘플에서 SDK 제거 후 빌드 |
| 단일 카테고리에 제공사 둘 등록 | 설정 창 오류, 런타임은 첫 번째만 | EditMode |
| 설정 창에서 카테고리 적용 | 공통 패키지만 있는 빈 프로젝트에서 광고를 누르면 같은 태그의 광고 패키지가 설치되고 체크 표시 | 빈 프로젝트, 사람이 직접 |
| 설정 창에서 제공사 상태 | SDK 없는 제공사는 "SDK 없음"으로 나오고 적용할 수 없다. SDK를 설치하면 "설치됨", 체크하면 프로필에 등록돼 "적용됨" | 빈 프로젝트, 사람이 직접 |
| SDK 설정 값 불일치 | 설정 창의 Android 앱 ID와 `GoogleMobileAdsSettings` 값이 다르면 경고, 반영 버튼으로 맞춰진다 | 샘플 프로젝트 |
| 매뉴얼만으로 연결 | 빈 프로젝트에서 매뉴얼만 보고 해당 SDK를 설치해 동작 확인까지 간다. 막힌 곳은 매뉴얼에 반영 | 제공사마다 1회, 사람이 직접 |
| 패키지 버전 올림 | 샘플이 태그를 바꿔 새 버전을 받고, CHANGELOG의 할 일대로 고쳐 빌드 | 10.3 절차 |

---

## 9. 플랫폼별 빌드와 예상 이슈

기록할 거리가 생기는 곳이다. 겪은 것은 `docs/platform-notes.md`에 원인, 확인 방법, 해결로 남기고, 해당 제공사 매뉴얼의 "문제 해결"과 연결한다.

**Android**
- Firebase, AdMob, Adjust가 같은 Android 라이브러리(Play Services, AndroidX)를 다른 버전으로 요구할 수 있다. External Dependency Manager로 해결하고, 제공사 조합별로 해결 전후 Gradle 의존성 목록을 기록한다.
- `AndroidManifest` 병합 충돌, AdMob 앱 ID 메타데이터, 최소와 대상 SDK 버전, Custom Gradle 템플릿 사용 여부.
- 64비트(IL2CPP, ARM64), AAB 빌드. 제공사 등록 코드가 코드 제거로 빠지지 않는지(5.3).

**Steam (Windows)**
- `steam_appid.txt`(480)를 실행 파일 옆에 둔다. 빌드 후처리로 복사한다.
- `SteamAPI.Init` 실패 처리, 매 프레임 `SteamAPI.RunCallbacks`, 종료 시 `SteamAPI.Shutdown`. 공통 패키지 `Vendors/Steamworks`에서 한 번만 한다.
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
- 호환이 깨지는 변경은 메이저(0.x 동안은 마이너), 기능 추가는 마이너, 수정은 패치. 제공사 추가는 기능 추가(마이너)다.
- `CHANGELOG.md`는 패키지마다 두고 "게임팀이 할 일" 항목을 따로 쓴다. 할 일이 없으면 "없음"이라고 쓴다. 제공사가 요구하는 SDK 버전이 바뀌면 할 일에 적는다.
- 공개 API를 작게 둔다. 확장을 허용하지 않는 클래스는 `sealed`, 내부 구현은 `internal`. 바뀔 수 있는 값은 `const`가 아니라 `static readonly`로 둔다(설치한 쪽 어셈블리에 값이 박히지 않게). 제공사 기반 클래스는 새 제공사를 위해 공개하되 멤버를 최소로 둔다.

### 10.2 설치 방법 (README에 그대로 실음)

필요한 카테고리만 적는다. 광고만 쓸 때:

```json
"com.frenil.platform-services": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#v0.1.0",
"com.frenil.platform-services.ads": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.ads#v0.1.0"
```

그다음 쓸 광고 SDK를 각 제공사 매뉴얼대로 설치하고 프로필에 등록한다.

- UPM의 `package.json` `dependencies`에는 Git URL을 적을 수 없다 `[확인: Unity 6000.3에서도 그대로인지]`. 그래서 카테고리 패키지는 공통 패키지를 자동으로 끌어오지 못한다. 게임팀이 공통 패키지 줄을 함께 적어야 하고, 빠뜨리면 컴파일 오류가 난다는 것을 README 설치 절 첫 줄에 적는다.
- 공통 패키지와 카테고리 패키지의 태그가 다르면 공통 패키지 초기화 때 개발 빌드 오류 로그를 낸다(패키지 버전을 서로 비교).

### 10.3 업그레이드 확인 절차

릴리스마다 한 번 한다.

1. 저장소 밖의 빈 Unity 프로젝트(또는 이전 태그로 설치해 둔 확인용 프로젝트)의 manifest를 새 태그로 바꾼다.
2. 깨끗한 Library에서 열어 컴파일, EditMode, PlayMode 테스트를 돌린다.
3. 카테고리 조합을 바꿔(ads만, purchase만, 전체) 각각 컴파일되는지 본다.
4. 호환이 깨지는 변경이 있었다면 CHANGELOG의 할 일만 보고 고칠 수 있었는지 기록한다.
5. 설치 과정에서 나온 문제(.meta 누락, asmdef 참조, versionDefines 동작)는 패키지에 반영하고 패치 버전을 낸다. 재사용 패키지 작업에서 .meta 누락을 겪은 적이 있으므로 첫 릴리스에서 특히 본다.

---

## 11. CI (Jenkins)

| 단계 | 내용 | 실패 시 |
|---|---|---|
| 트리거 | 저장소 푸시 Webhook. 태그 푸시는 릴리스 작업 | |
| Headless 테스트 | `Tests.Headless` (.NET) | 중단 |
| EditMode, PlayMode | 저장소 프로젝트에서 패키지 테스트 실행. fake 제공사만 사용 | 중단 |
| 카테고리 조합 컴파일 | 빈 프로젝트에 카테고리를 하나씩만 설치해 컴파일 | 중단 |
| 빌드 | Android(AAB 또는 APK), Windows(Steam), WebGL | 해당 플랫폼 실패 기록, 나머지 계속 |
| 배포 | WebGL을 GitHub Pages에 올린다 (main만) | 중단 |
| 릴리스 | 태그 작업에서 위 단계가 모두 성공해야 GitHub 릴리스를 만든다 | 릴리스 안 함 |
| 알림 | 결과를 Webhook으로 메신저에 보낸다 (커밋, 단계별 결과, 빌드 크기) | |

- 키와 설정 파일(`google-services.json`, Adjust 토큰, Firebase 웹 설정)은 Jenkins Credentials로 넣고 저장소에 두지 않는다. 키가 없으면 해당 제공사를 프로필에서 빼고 fake 제공사로 빌드한다.
- 실제 SDK를 붙인 빌드의 동작 확인은 사람이 기기에서 한다. CI는 컴파일과 fake 제공사 테스트까지 보장한다고 README에 적는다.

---

## 12. 작업 기록 규칙

- `docs/AI.md`: 작업 단위마다 세 줄. 내가 정한 기준과 완료 조건, Claude Code에 맡긴 것, 내가 직접 확인한 것(실행, 테스트, 로그). 원인을 도구가 찾았으면 그렇게 적는다. 면접에서 그대로 말할 수 있는 수준으로 쓴다.
- `docs/platform-notes.md`: 플랫폼별 이슈의 원인, 확인 방법, 해결. 제공사 매뉴얼의 "문제 해결"이 여기를 가리킨다.
- 수치(빌드 크기, 시간)는 조건(빌드 종류, 기기, 측정 방법)과 함께 적는다.

---

## 13. 마일스톤

단계마다 끝난 상태로 면접에서 말할 수 있도록 순서를 정했다. 범위가 넘치면 아래 "줄일 때" 순서대로 줄인다.

| 단계 | 내용 | 끝났다고 보는 기준 |
|---|---|---|
| M0 (1일) | `[확인]` 항목 확인: Adjust 계정, Firebase WebGL, Steam 480 Cloud와 업적, versionDefines와 defineConstraints와 .tgz, Git URL 의존 | 이 문서의 `[확인]` 갱신, 범위 조정 |
| M1 (2일) | 공통 패키지(결과 타입, 등록, 조합 방식, 프로필, 초기화 순서), 카테고리 패키지 뼈대와 fake 제공사, 미지급 대기열, 폴링 정책, 광고 우선순위 선택, FakeBackend, Headless 테스트 | 8장의 Headless 항목 통과, 빈 프로젝트에 ads만 설치해 컴파일 |
| M2 (1.5일) | WebGL: 샘플 게임, Firebase JS 로그인과 분석, 웹 결제 흉내, GitHub Pages 배포 | 공개 주소에서 로그인, 이벤트 전송, 웹 결제 폴링 시연 |
| M3 (1.5일) | Steam: 공유 초기화, 480 로그인, 업적, 오버레이 입력 정지, 결제 흐름 흉내 | Windows 빌드에서 시연 |
| M4 (2.5일) | Android: Firebase, Unity IAP, Adjust, 광고 AdMob과 Yandex 단일과 조합, Gradle 정리 | 실기기에서 로그인, 제공사별 광고 보상, 우선순위 대체, 테스트 결제 흐름 |
| M5 (1.5일) | 설정 창, 제공사 매뉴얼 전부 작성과 매뉴얼만으로 연결 검증, v0.1.0 태그, 빈 프로젝트에서 Git URL 설치, 업그레이드 확인 | 10.3 절차 1회 통과, 매뉴얼 검증 표시 |
| M6 (1일) | Jenkins 세 플랫폼 파이프라인, 카테고리 조합 컴파일, Webhook 트리거와 알림 | 태그 푸시로 릴리스까지 자동 |
| 선택 | Steam Cloud와 충돌 규칙, iOS 빌드, 전면 광고 형식 | |

**진행 상황 (2026-11-22)**

- 공통 패키지(등록, 조합, 프로필, 진입점, 설정 창), 다섯 카테고리 뼈대, ui-system 테스트 씬: 완료.
- **광고 카테고리 1차 마무리**. M4의 광고 부분을 당겨서 끝냈다.
  - 제공사: AdMob, Yandex Mobile Ads, fake 3개. Unity Ads와 AppLovin MAX는 뺐다(14장).
  - 우선순위 대체, 엣지케이스 처리(6.3), 보상 지급 대기열과 재시도, `testing` 패키지의 가짜 서버.
  - 확인: EditMode 75개, PlayMode 8개(fake 타이밍, AdMob 에디터 흐름, 샘플 씬 시나리오). BlueStacks에서 AdMob·Yandex 테스트 광고와 양방향 우선순위 대체.
  - 문서: 광고 세팅 매뉴얼 `setup.md`, 제공사 매뉴얼 `admob.md`·`yandex.md`, 규칙 `index.md`.
  - 남은 것: 실제 휴대폰 확인. 광고 동의(UMP)는 하지 않기로 했다(1.1). 수명 처리와 자동 재전송은 2026-11-24에 했다(아래).
- **결제 카테고리 1단계 (2026-11-23)**: M1의 결제 부분.
  - 순수 로직: 미지급 대기열(`PurchaseGrantQueue`), 웹 결제 폴링 일정(`PollingSchedule`).
  - 결제 흐름(`PurchaseService`): 주문 → 결제 → 디스크 저장 → 지급(재시도, Pending) → 구매 확정, 복구도 같은 경로. 6.4 "구현에서 정한 것".
  - 가짜 스토어(`fake`), `testing` 패키지의 `FakePurchaseBackend`.
  - 확인: EditMode 104개(결제 29개 추가). 8장 결제 항목 중 웹 결제 흐름을 뺀 전부.
- **결제 카테고리 2단계 (2026-11-23)**: 테스트 씬.
  - `PlatformServicesTest` 씬의 결제 카테고리가 결제 테스트 창을 연다: 상품 목록과 구매, 같은 상품 2번 연속, 복구, 앱 재시작 흉내(서비스를 다시 만들어 디스크 대기열을 다시 읽고 복구).
  - 결제 엣지케이스 시나리오 13개: 정상, 취소, 스토어 실패, 서버 주문 실패, 지급 응답 유실, 서버 3회 실패(확인 중 팝업 → 다시 시도), 영수증 검증 실패, 결제 직후 앱 종료, 구매 확정 실패, 한정 수량, 결제 창 연타, 1초 안 재입력, 사용자 ID 없음. 모두 가짜 스토어와 가짜 서버로 흉내 낸다.
  - 씬을 시작하면 지난 실행의 미지급 구매를 복구한다.
  - 확인: EditMode 104개, PlayMode에서 시나리오 9개를 차례로 눌러 기대한 로그가 나오는지 확인.
- **결제 카테고리 3단계 Unity IAP (2026-11-23)**: M4의 결제 부분 중 Android 실기기 결제를 뺀 것.
  - 어댑터 `unity-iap`: Unity IAP 5.5.1의 `StoreController`. 구매 확정은 서버 지급 확인 뒤에만 하고, 남은 거래는 `FetchPurchases`의 미확정 주문으로 복구한다. 상품 목록은 설정 에셋(`UnityIapSettings`), 이름과 가격은 스토어 값.
  - 설정 창: SDK 설치 버튼, 샘플 상품 채우기, 상품 ID 점검. 연결 매뉴얼 `Documentation~/providers/unity-iap.md`.
  - Android 프로필의 결제를 `unity-iap`로 바꿨다(Windows는 `fake` 그대로). 샘플 프로젝트 manifest에 `com.unity.purchasing` 5.5.1 추가.
  - 확인: 에디터 IAP 가짜 스토어로 초기화 → 상품 3개 조회 → 소모품·비소모품 구매 → 서버 지급 → 구매 확정(PlayMode, 복사본). EditMode 104개.
  - 다음 단계: Google Play 내부 테스트 트랙 실결제 확인(계정 필요), 웹 결제 흉내(M2), Steam 결제 흉내(M3).
  - **결제는 여기서 멈춤 (2026-11-23).** 남은 것: 스토어별 제공사 분리(`google-play`, `app-store`로 플랫폼마다 바꿔 끼우기, iOS는 Mac과 Apple Developer 계정 필요), Google Play 실결제 확인(Play Console 계정 필요), `web-sim`(M2), `steam-sim`(M3), 테스트 창의 fake 전용 카운터를 다른 제공사에서 숨기기.
  - 2026-11-24: `web-sim`과 카운터 숨기기를 했다. `steam-sim`은 만들지 않고, 스토어별 제공사 분리는 미룬다.
- **계정 카테고리 1단계 (2026-11-23)**: M1의 계정 부분.
  - 순수 로직(`Auth.Core`): 세션 저장(`AuthSession`), 세션 판단(`SessionPolicy`: 없음, 사용 가능, 만료, 다른 계정).
  - 로그인 흐름(`AuthService`): SDK 로그인 → 서버 검증 → 게임 사용자 ID → `PlatformServices.Player`. 초기화 단계 `Auth`에서 창 없는 자동 로그인. 6.1 "구현에서 정한 것".
  - 가짜 SDK `fake`(`FakeAuthProvider`, `FakeAuthAccount`)와 가짜 서버 `FakeAuthBackend`(testing 패키지, `PS_HAS_AUTH`).
  - 확인: EditMode 140개(계정 36개 추가).
- **계정 카테고리 2단계 (2026-11-23)**: 테스트 씬.
  - `PlatformServicesTest` 씬의 계정 카테고리가 계정 창을 연다: 로그인(창), 창 없이 로그인, 로그인 2번 연속, 로그아웃, 앱 재시작 흉내, 서버 다시 연결. 상태에 게임 사용자 ID, SDK 사용자, 저장 세션, 서버 사용자 수와 검증 요청 수.
  - 계정 엣지케이스 시나리오 15개. 적용은 앱 재시작과 같아서 자동 로그인 결과가 바로 나온다.
  - 샘플이 직접 넣던 사용자 ID를 로그인 결과로 바꿨다. 광고·결제 시나리오는 초기화(자동 로그인) 뒤에 사용자 ID 설정을 적용한다. 계정이 미지원일 때만 고정 ID(`sample-player`).
  - 프로필(Windows, Android)에 계정 `fake`.
  - 테스트 씬에서 찾아 고친 것: 자동 로그인이 오래 걸리면 초기화가 끝날 때까지 로그아웃이 막혔다 → 제공사 초기화 뒤에는 로그아웃(자동 로그인 취소)을 받는다. 자동 로그인 실패 사유를 게임이 알 수 없었다 → `LastSignInError`.
  - 확인: EditMode 141개, PlayMode 11개(계정 창 시나리오 9개를 차례로 눌러 기대 로그 확인, 광고·결제 스모크 포함, 복사본).
  - 다음 단계: Firebase(M4), Firebase JS(M2), Steam(M3).
- **분석 카테고리 1단계 (2026-11-23)**: M1의 분석 부분.
  - 순수 로직(`Analytics.Core`): 스키마 검사, 이름 매핑(그대로, 일부 제외, 토큰 표)과 누락·이름 규칙 검사, 수집 동의.
  - 동시 전송(`AnalyticsService`): 동의 → 스키마 → 제공사별 매핑 → 모든 제공사로 동시에. 한 제공사 실패·지연·초기화 실패에도 나머지는 계속. 5.6과 6.2 "구현에서 정한 것".
  - 공통 이벤트 통로 `PlatformEvents`(공통 패키지). 광고·결제·계정이 분석을 참조하지 않고 결과를 내보내고, 분석이 스키마에 있는 것만 기록한다.
  - 가짜 제공사 `fake`, `fake-b`.
  - 확인: EditMode 225개(분석 39개 추가).
  - 다음 단계: 테스트 씬의 분석 창과 엣지케이스 시나리오, 로비 게임에 스키마 연결, Firebase·Adjust(M4), local-log(M3).
- **분석 카테고리 2단계 (2026-11-23)**: 테스트 씬과 게임 연결.
  - `PlatformServicesTest` 씬의 분석 창: 수집 동의(동의, 거절, 초기화), 정상·없는 이벤트·타입 틀림 보내기, 매핑 검사, 앱 재시작 흉내. 제공사마다 결과와 `local-log` 파일 마지막 줄.
  - 분석 엣지케이스 시나리오 12개: 정상, 동의 전, 거절 후 재시작, fake-b 전송 실패, 응답 없음(5초), 2초 지연, 초기화 실패(하나, 둘), 매핑 없음, Firebase 이름 규칙, 스키마 불일치, 공통 이벤트 기록.
  - `local-log` 제공사(JSON Lines, 크기 넘김). 프로필(Windows, Android)에 `fake`, `fake-b`, `local-log`.
  - 테스트 씬에서 찾아 고친 것: 자동 로그인(계정 단계)이 분석(서비스 단계)보다 먼저 끝나 `login`이 사라졌다 → 공통 이벤트 대기열. 게임이 초기화 전에 동의를 물을 수 없었다 → 초기화 전 동의 읽기·저장. 공통 이벤트의 제공사별 결과를 볼 수 없었다 → `Tracked`.
  - 로비 게임: 스키마 에셋(`LobbyAnalyticsSchema`, 공통 이벤트 + `chapter_entered`), Boot의 로그인 전 동의 질문, 챕터 입장 이벤트.
- **저장 카테고리 1단계 (2026-11-23)**: M3의 저장 부분 중 Steam Cloud를 뺀 것.
  - 순수 로직(`CloudSave.Core`): 저장 봉투(형식 버전, 저장 버전, 시각, 기기, 사용자, 체크섬), 충돌 규칙, 형식 변환.
  - 저장 흐름(`CloudSaveService`): 기기 사본(백업, 바꿔 끼우기) → 클라우드 업로드, 업로드 대기와 동기화, 다른 기기 저장 보호, 같은 버전 충돌 질문, 사용자별 분리. 6.5 "구현에서 정한 것".
  - 제공사 `local-file`, 가짜 클라우드 `fake`. 프로필: Windows `fake`(Steam Cloud 자리), Android `local-file`.
  - 테스트 씬 저장 창과 시나리오 11개: 정상, 첫 실행, 오프라인 저장 → 다시 연결, 다른 기기가 더 새로 저장, 같은 버전 충돌, 사본 깨짐, 사본·백업 모두 깨짐, 미래 형식, 이전 형식 변환, 쓰기 실패, 응답 없음(10초).
  - 로비 게임: 고른 캐릭터·코스튬·챕터를 슬롯 `lobby`에 저장하고 로그인 뒤 불러온다.
- **업적 카테고리 1단계 (2026-11-23)**: M3의 업적 부분 중 Steam을 뺀 것.
  - 순수 로직(`Achievements.Core`): 기록 규칙(진행도는 줄지 않음, 달성은 한 번), 반영 대기, 플랫폼 상태 합치기.
  - 업적 흐름(`AchievementService`): 기기 기록 → 플랫폼 반영, 반영 대기와 동기화, 다른 기기 달성 합치기, 사용자별 기록, 공통 이벤트 `achievement_unlocked`. 6.6 "구현에서 정한 것".
  - 가짜 플랫폼 `fake`. 프로필: Windows `fake`(Steam 자리), Android는 업적 없음(미지원).
  - 테스트 씬 업적 창과 시나리오 8개: 정상, 오프라인 달성 → 다시 연결, 반영 거절 → 재시작, 응답 없음(10초), 다른 기기 달성, 줄어드는 진행도·이미 달성, 정의에 없는 업적, 계정 바뀜.
  - 로비 게임: 첫 구매, 광고 3번 보기, 첫 챕터 입장. 달성하면 토스트.
- 확인(분석 2단계, 저장, 업적): EditMode 274개, PlayMode 28개(복사본). PlayMode에서 분석·저장·업적 창 시나리오를 차례로 눌러 기대 로그 확인, 로비 Boot 동의 → 로그인 → 광고·구매 → 분석 기록·업적·진행 저장 확인(복사본).
- 남은 것(외부 계정·SDK가 필요): Steam(M3: Steamworks.NET, AppID 480 로그인·업적·Steam Cloud·오버레이), Firebase·Adjust(M4: 프로젝트와 계정), WebGL(M2: Firebase JS, 웹 결제 흉내, GitHub Pages), Google Play 실결제(Play Console).
- **수명 처리, 자동 재전송, 웹 결제 흉내 (2026-11-24)**
  - 공통 `AppLifecycle`: 앱이 멈춘 시간을 시간 제한에서 뺀다(5.5). 광고 중 게임 일시정지·오디오 정지는 Android가 스스로 하므로 만들지 않는다.
  - 초기화 5단계를 카테고리가 맡는다(5.3): 결제는 초기화와 사용자 변경 때 미지급 복구, 광고 보상은 로그인 때 재전송. 로비와 테스트 씬의 직접 호출을 지웠다.
  - 결제 `web-sim`(6.4 "웹 결제 흉내 구현에서 정한 것"). 테스트 씬 결제 시나리오 5개 추가(탭 복귀, 돌아오지 않음, 닫음, 20초 뒤 결제, 최대 대기 초과 뒤 복구). 웹 시나리오는 지금 프로필을 복사해 결제만 `web-sim`으로 바꾼다.
  - 결제 테스트 창: 가짜 스토어 카운터는 `fake`일 때만, 웹 결제 카운터(페이지, 열린 주문, 결제됨·미확정, 조회 수)는 `web-sim`일 때만 보인다.
  - 확인: EditMode 289개(15개 추가), PlayMode 29개(복사본, 웹 결제 시나리오 스모크 추가). 기존 광고·결제 재시작 시나리오와 로비 스모크도 자동 처리로 통과.
- **M5 설치 확인, M6 Jenkins, Steam, Firebase 코드 (2026-11-24)**
  - M5: 저장소 밖 빈 프로젝트 세 개(ads만, purchase만, 전체 + testing)에 커밋 `ddfad29`를 Git 주소(`git+file`)로 설치해 컴파일했다. 오류 0, .meta 누락 없음, SDK 없는 제공사 어셈블리는 빠짐. 전체 프로젝트 EditMode 244개 중 2개 실패: 광고 카탈로그 테스트가 개발 프로젝트에 AdMob·Yandex SDK가 있다고 가정했다 → SDK가 없으면 건너뛰게 고쳤다. 태그(v0.1.0) 설치와 업그레이드 확인(10.3)은 태그를 푸시한 뒤 한다.
  - 매뉴얼 점검: SDK 제공사 매뉴얼은 4.4의 절 순서를 지킨다. 카테고리 비교표(`index.md`)는 광고에만 있고, 나머지는 패키지 README의 제공사 표가 대신한다.
  - M6: `ci/package-combos.ps1`(빈 프로젝트에 공통 + 카테고리 하나씩, 전체를 `file:`로 설치해 컴파일, 7개 통과), `ci/release.ps1`(태그와 package.json 버전, CHANGELOG 확인 → GitHub 릴리스와 테스트 앱 첨부), `ci/notify.ps1`(Discord). Jenkinsfile에 조합 컴파일 단계, 태그 빌드의 릴리스 단계, 알림. 설정은 `docs/lobby-flow/guides/jenkins-setup.md` 5-1절. Jenkins에서 실제로 돌리는 것은 아직이다.
  - 고친 것: PowerShell 5.1에서 `Start-Process -Wait`가 Unity가 남기는 자식 프로세스까지 기다려 끝나지 않았다 → 본체만 기다리고 종료 코드를 보존한다(`ci/unity.ps1`도 같이). `Set-Content -Encoding utf8`이 manifest에 BOM을 붙여 Unity가 읽지 못했다.
  - Steam(M3): Steamworks.NET 2025.165.0(SDK 1.65). 공통 초기화 `SteamworksVendor`(처음 쓰는 제공사가 한 번 초기화, 매 프레임 콜백, 오버레이 동안 `AppLifecycle` 멈춤). 초기화 단계 `Vendors`를 따로 돌리지 않고 제공사 초기화 안에서 공통 초기화를 부르는 방식으로 했다. 제공사: 계정 `steam`(인증 세션 티켓), 업적 `steam`(달성만 Steam에, 진행도는 기기 기록), 저장 `steam-cloud`(ISteamRemoteStorage). 480용 티켓 확인 `SteamTicketCheckBackend`.
  - Steam 확인: 실제 Steam 클라이언트와 앱 480으로 PlayMode 4개 통과(`Assets/Sample/Tests/Steam`). 티켓 발급과 확인(같은 클라이언트의 BeginAuthSession이 자기 티켓을 인정), 다른 SteamID 티켓 거절, Steam Cloud 쓰기·읽기·지우기, Spacewar 업적 달성·읽기·초기화. 오버레이는 흉내로만 확인했고 실제 오버레이(Windows 빌드), 프로필 전환과 테스트 씬 연결은 아직이다. Windows 프로필은 fake 시나리오 때문에 그대로 두었다.
  - Firebase(M4): 공통 초기화 `FirebaseVendor`, 계정 `firebase`(익명 로그인, ID 토큰), 분석 `firebase`(동의 전 자동 수집 끔, `FirebaseNameRule`) 어댑터와 매뉴얼. SDK는 UPM .tgz 설치만 지원한다(`versionDefines`로 심볼을 잡으려고). SDK와 프로젝트가 없어 컴파일과 동작은 `[미검증]`.
  - 광고 휴대폰 확인 순서를 `setup.md` 7절에 적었다. 확인은 사람이 한다.
  - 확인: EditMode 296개 통과, 조합 컴파일 7개 통과, Steam PlayMode 4개 통과.
- **WebGL (M2, 2026-11-24)**
  - WebGL 빌드 모듈 설치. `AppBuild`에 WebGL(테스트 앱만, gzip + 압축 풀기 대체로 GitHub Pages 대응, 개발 빌드 아님). WebGL 프로필: 광고 fake, 결제 `web-sim`, 계정 fake, 분석 `local-log` + `firebase-web`, 저장 `local-file`, 업적 없음.
  - Firebase JS 브리지(`Vendors/FirebaseWeb`: `.jslib` + `FirebaseWebBridge`)와 계정·분석 `firebase-web`. SDK는 CDN에서 받고 설정은 `StreamingAssets/firebase-web-config.json`(커밋 안 함, Jenkins Secret file). 설정이 없어 Firebase 쪽 동작은 `[미검증]`.
  - Pages 배포: `ci/pages.ps1`(gh-pages 브랜치에 빌드를 통째로 올림), Jenkins `DEPLOY_WEBGL`. 실제로 올리지는 않았다.
  - WebGL 빌드에서 찾아 고친 것: Steam 어셈블리가 에디터 대상 WebGL에서 컴파일 오류(`UNITY_STANDALONE_WIN` 조건 추가, 4.3). 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빠짐(`local-file` 미지원) → 제공사마다 `AlwaysLinkAssembly`(4.3). 테스트 화면 한글이 안 보임(WebGL에는 OS 글꼴 대체가 없다) → WebGL에서만 기본 글꼴 Text를 나눔고딕으로 바꾸는 `WebGLKoreanFont`.
  - 확인: 로컬 웹 서버로 빌드(23.8MB)를 열어 초기화, 자동 로그인(fake), 웹 결제 흉내 `gem_100` 지급과 구매 확정, 수집 동의 → `stage_cleared` → `local-log` 기록을 확인했다.
  - 알려진 것: Resources의 `PlatformServicesConfig`가 모든 플랫폼 프로필을 빌드에 넣어, WebGL에 없는 SDK 설정 에셋(AdMob, Yandex, IAP) 때문에 "스크립트 없음"과 직렬화 크기 경고가 나온다. 동작에는 영향이 없다. 나눔고딕 TTF가 Resources 참조로 모든 샘플 빌드에 들어간다.
- **테스트 씬 샘플 (2026-11-24)**
  - `Assets/Sample`의 씬, 스크립트, 프리팹을 testing 패키지 `Samples~/PlatformServicesTest`로 옮겼다(GUID 유지). 다른 프로젝트에서 혼자 돌도록 샘플 프로필(개발 Windows 프로필과 같은 fake 구성)과 가짜 광고 설정, UISystem 부팅 설정 원본, 나눔고딕(OFL)을 함께 넣었다. 로비 모듈 것에 기대던 글꼴과 부팅 설정을 샘플 것으로 바꿨다.
  - 공통: `PlatformServicesConfig.FallbackProfile`(설정 에셋에 현재 빌드 대상 프로필이 없을 때). 테스트 화면이 샘플 프로필을 넣는다.
  - 샘플 `Editor`: 프로젝트에 `Resources/UIBootstrap`이 없으면 샘플 폴더에 만든다.
  - 카테고리별 컴파일: 샘플 asmdef가 카테고리 패키지마다 `PS_SAMPLE_HAS_*`를 잡고(`versionDefines`), 카테고리 전용 파일(창, 시나리오)과 공용 파일의 카테고리 부분을 그 심볼로 감싼다. 없는 카테고리의 창 클래스는 빈 클래스로 남겨 창 프리팹이 스크립트를 잃지 않게 한다. 테스트 화면은 없는 카테고리 버튼을 끄고 "미설치 · 카테고리 적용 필요"와 적용할 패키지를 알린다. 카테고리를 설치하면 다시 컴파일되어 켜진다. 샘플 본체는 UISystem이 있을 때만 컴파일한다(`defineConstraints`). 아무것도 참조하지 않는 `Requirements` 어셈블리가 UISystem이 없을 때 알리고, 빠진 UISystem과 카테고리를 메뉴로 한꺼번에 설치한다(testing 패키지 Git 주소에서 `path`만 바꿈).
  - 확인(빈 프로젝트, PlayMode): 광고 + UISystem만 → 광고 버튼만 켜짐, 나머지 다섯 "미설치", 광고 창 열림, 경고 없음. 계정, 결제 추가 → 세 버튼 켜짐. 전부 추가 → 여섯 창 모두 열림. 개발 프로젝트 EditMode 296개 통과. 메뉴 설치는 Git 설치 프로젝트에서 확인하지 않았다.
  - 확인: 개발 프로젝트 EditMode 296개 통과(사본 포함 컴파일). 저장소 밖 빈 프로젝트에 여섯 카테고리, testing, UISystem을 설치하고 Package Manager API(`Sample.Import`)로 가져와 PlayMode 1개 통과: 샘플 프로필로 초기화, 자동 로그인, UI 부팅 설정 자동 생성, 여섯 카테고리 창 열림, 오류와 경고 없음.
  - 남은 것: 원격 Git 주소로 받아 Package Manager 화면에서 가져오기(사람이 직접).
- **리소스 카테고리 (2026-11-25)**
  - `com.frenil.platform-services.content`: 서비스(확인, 받아 둔 리소스로 시작, 라벨 크기와 다운로드, 캐시 지우기, 로드와 화면 단위 묶음), `addressables`와 `fake` 제공사, 공통 이벤트 `content_downloaded`, 설정 창, EditMode 11개. Delivery 패키지의 실행 코드(패치 서비스, 모의 패치, 핸들 묶음, 카운터, 용량 표시)를 옮기고 Delivery에는 CCD 주소와 에디터 도구만 남겼다(6.7).
  - 로비: Boot 패치, 챕터 다운로드, 로비 화면 리소스, 데이터 로드, 미리보기 로드, 테스트 메뉴가 리소스 카테고리를 쓴다. CCD 배지는 `IContentCatalogGuard`. 프로필: Windows/Steam `fake`(기본 실제 통과), Android `addressables`, WebGL은 리소스 없음(테스트 앱이 원격 콘텐츠를 싣지 않는다).
  - 테스트 씬: 리소스 창과 시나리오 9개. 조합 컴파일에 `content`(Addressables 없이), `content-addressables` 추가해 9개 통과. 그 과정에서 찾은 것: 공통 패키지의 WebGL Firebase 브리지가 `UnityWebRequest` 모듈을 쓰는데 의존성이 없어 빈 프로젝트 전체 조합이 컴파일되지 않았다 → `package.json`에 모듈 의존성. Addressables 제공사가 `AudioClip`을 직접 써 오디오 모듈 없는 프로젝트에서 오류 → 주 에셋으로 읽게 바꿈.
  - 확인: EditMode 307개, 로비 PlayMode 9개, Boot 임시 PlayMode(카탈로그 확인, 데이터 4개 로드, 보유 수 0), 빈 프로젝트 샘플 PlayMode(리소스 창, 확인 24.0MB, 받기, 로드).
- **Firebase 웹 확인 (2026-11-25)**: 테스트용 Firebase 프로젝트로 WebGL 테스트 앱(계정 `firebase-web`, 분석 `local-log` + `firebase-web`)을 로컬 웹 서버에서 열어 초기화, 익명 로그인(uid 기억), 이벤트 전송을 확인했다. WebGL 프로필의 계정을 `firebase-web`으로 바꿨다. 처음 콘솔에서 Authentication을 시작하지 않아 `CONFIGURATION_NOT_FOUND`가 나왔고 매뉴얼 문제 해결에 더했다. GA4 DebugView는 보지 않았다.
- **Firebase Android 확인 (2026-11-25)**: Firebase Unity SDK 14.2.0(.tgz, `LocalPackages/`, 커밋 안 함)을 넣고 Android 프로필의 계정을 `firebase`, 분석에 `firebase`를 더해 테스트 앱을 BlueStacks에서 확인했다. 초기화, 익명 로그인(앱을 다시 켜도 같은 uid), `stage_cleared` 업로드(logcat `FA-SVC`). AdMob, Yandex, Unity IAP와 Gradle 충돌 없음. 찾은 것: `google-services.json`에 Player Settings 기본 패키지 이름이 없으면(테스트 앱 이름만 있으면) batchmode에서 Firebase 설정이 경고 없이 빠진다 → 두 앱을 등록한 파일을 쓴다(매뉴얼). Firebase가 만드는 Gradle 템플릿은 SDK 없는 클론을 깨므로 커밋하지 않는다. 확인 뒤 Android 프로필은 `fake`로 되돌렸다(SDK 없는 CI와 로비의 데모 계정 전환이 `fake`를 쓴다).
- **Steam 프로필과 테스트 씬, 오버레이 (2026-11-25)**: `AppBuild`에 `-profile <이름>`(빌드 동안만 설정 에셋의 그 플랫폼 칸을 바꿈)과 메뉴 "플랫폼 서비스 테스트 앱 (Windows, Steam 프로필)". Windows 빌드에서 Steam 티켓 로그인, 업적(달성, 진행도, `ACH_UNKNOWN`), Steam Cloud(남은 이전 저장으로 `SAVE_CONFLICT` → 불러오기 → rev 2), 오버레이 멈춤(열 때와 닫을 때 `AppLifecycle.ActiveSeconds`가 같음)을 확인했다. 오버레이는 Steam 클라이언트로 실행할 때만 떴다(직접 실행은 D3D12, D3D11, `steam_appid.txt` 모두 안 됨). 테스트 씬의 계정, 업적, 저장 창은 fake가 아니면 시나리오를 막고 fake 전용 상태(가짜 SDK 계정, 가짜 플랫폼 진행도, 가짜 클라우드 내용)를 숨긴다. 함께 고친 것: 설정 에셋이 모든 플랫폼 프로필을 빌드에 넣어 다른 플랫폼 SDK 설정 에셋의 "스크립트 없음" 오류가 나던 것(위 WebGL 알려진 것) → 공통 `ConfigBuildStrip`이 빌드 동안만 다른 플랫폼 칸을 비운다(Windows 빌드에서 오류 0 확인, WebGL과 Android는 다시 빌드하지 않음).
- 남은 것: GitHub Pages 첫 배포, 휴대폰 광고 확인, v0.1.0 태그와 10.3 업그레이드 확인, Jenkins 실행 확인.

**줄일 때 순서:** 저장(6.5) → 광고 제공사 실제 표시 확인을 AdMob 하나로(Yandex는 빌드까지, 여러 제공사 조합은 fake 테스트로) → Adjust 실제 전송(매핑 테스트만 남김) → Steam 결제 흉내 → Jenkins 릴리스 자동화(빌드까지만). 공통 패키지의 등록과 조합, 코어 대기열, 카테고리 분리, WebGL, Steam 로그인은 줄이지 않는다.

---

## 14. 열린 결정

| 항목 | 현재 안 | 결정 시점 |
|---|---|---|
| 저장소와 패키지 이름 | `unity-platform-services`, `com.frenil.platform-services`, `com.frenil.platform-services.<카테고리>` | M0 |
| 패키지 분할 | **결정(2026-11-22)**: 카테고리 패키지 + 카테고리 안의 제공사별 asmdef. 제공사별 별도 패키지는 패키지 수와 manifest 줄이 너무 늘어 택하지 않음 | 결정됨. M5에서 실제 설치 경험으로 다시 본다 |
| 제공사를 공통 코드에 붙이는 방식 | **결정(2026-11-22)**: 제공사별 asmdef + 실행 시 등록. `partial` + `#if`로 공통 클래스에 붙이는 방식은 쓰지 않는 제공사 코드가 공통 어셈블리에 남아 택하지 않음. 소스 파일까지 프로젝트에서 없애야 하면 제공사별 패키지로 나누는 것을 다시 검토(설정 창이 설치를 대신하므로 manifest 부담은 줄어든다) | 결정됨 |
| 설정 창 구성 | **결정(2026-11-22)**: 플랫폼(카테고리 목록) → 카테고리(제공사 목록) → 제공사(매뉴얼, 설정 입력, SDK 설정 파일 연결) 세 단계 (5.4) | 결정됨. 화면 배치는 M5에서 조정 |
| Unity Ads 제공사 | **결정(2026-11-22)**: 뺀다. 직접 연동(`com.unity.ads`) 지원이 2026-01-31에 끝났고(Unity 6.4 매뉴얼), 대안인 LevelPlay는 App Key와 광고 단위 인스턴스를 쓰는 별도 미디에이션 플랫폼이라 AdMob과 역할이 겹친다. 필요해지면 `levelplay` 제공사로 새로 추가한다 | 결정됨 |
| AppLovin MAX 제공사 | **결정(2026-11-22)**: 뺀다. 가입 신청에 "신규 퍼블리셔 계정을 받지 않는다"는 회신을 받아 SDK 키와 광고 단위를 받을 수 없다. 설치 프로그램은 UPM 레지스트리 `https://unity.packages.applovin.com/`(범위 `com.applovin.mediation.ads`, `.adapters`, `.dsp`)와 Google EDM 의존성을 추가하며, Unity EDM과 둘 중 하나를 고르라는 창이 뜬다는 것까지 확인했다. 가입이 열리면 다시 검토한다 | 결정됨 |
| 두 번째 실제 광고 SDK | **결정(2026-11-22)**: Yandex Mobile Ads. 계정, 앱 ID, SDK 키 없이 공개 데모 광고 단위(`demo-rewarded-yandex`)를 쓸 수 있는 거의 유일한 후보였다(Pangle·Meta는 계정 필요, LevelPlay는 App Key 필요, Google Ad Manager는 AdMob과 같은 SDK). 설치 방식(UPM)과 EDM 요구(Google EDM)가 AdMob과 달라 "서로 다른 SDK를 함께 붙일 때의 정리"를 보여 준다 | 결정됨 |
| 광고 다중 제공사의 기본 방식 | 우선순위 대체. 번갈아 표시(라운드 로빈)는 필요가 생기면 방식만 추가 | M4 |
| 사용자 ID 전달 | 공통 `IPlayerContext` | M1 |
| Firebase 웹 로그인 방식 | 익명 로그인 기본, Google 팝업은 선택 | M2 |
| 샘플 게임 내용 | 방치형 성장 한 화면(재화, 상점, 광고 보상 버튼, 업적 하나) | M1 |
| 알림 대상 | Discord Webhook (개인 사용이 간편) | M6 |
| iOS 포함 | 제외 | M4 이후 |
