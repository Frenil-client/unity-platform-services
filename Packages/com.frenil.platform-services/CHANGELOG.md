# Changelog

## [0.1.0] - 미출시

### 추가
- `Result`, `Result<T>`, `ServiceError`, `ErrorKind`, `ServiceState`
- 제공사 등록(`ProviderRegistry`), 카테고리 등록(`CategoryRegistry`, `ICategoryModule`)
- 제공사 선택 규칙(`ProviderSelection`)과 조합 방식(`CompositionMode`)
- 빌드 대상별 프로필(`PlatformServicesProfile`, `PlatformServicesConfig`)
- 진입점 `PlatformServices` (단계별 초기화, `Get<T>()`, `TryGet(Type)`), `PlayerContext`
- `MainThread.Post`: SDK 콜백을 메인 스레드로 넘긴다
- `AwaitableUtil`: 시간 제한(`WithTimeout`), 실제 시간 지연, 테스트용 즉시 지연과 끝나지 않는 Awaitable
- 공통 이벤트 통로 `PlatformEvents`: 광고·결제·계정·업적이 분석 패키지를 참조하지 않고 결과(`login`, `ad_reward_granted`, `purchase_completed`, `achievement_unlocked`)를 내보낸다
- `PlatformEvents.Record`: 기록자(분석)로 등록한다. 기록자가 없는 동안 나간 이벤트는 최근 64개까지 쌓아 두고 등록 때 넘긴다(자동 로그인이 분석 초기화보다 먼저 끝나도 `login`을 잃지 않는다). `Emitted`는 지켜보기만 하는 구독
- `PlatformServiceBase.OnReady`: 초기화가 성공해 Ready가 된 직후 한 번 불린다
- `PlatformServices.Build`가 버리는 서비스 중 `IDisposable`인 것을 정리한다(이벤트 구독 해제)
- `AppLifecycle`, `PauseClock`: 앱 일시정지(`OnApplicationPause`)와 다른 멈춤 원인(오버레이 등)을 이유별로 모은다. `AwaitableUtil.RealtimeDelay`(모든 시간 제한의 기본 지연)는 멈춘 시간을 세지 않는다
- Steamworks 공통 초기화 `SteamworksVendor`(Vendors/Steamworks, Steamworks.NET이 있을 때만): 처음 쓰는 제공사가 한 번 초기화, 매 프레임 콜백, 오버레이가 열린 동안 `AppLifecycle` 멈춤(`steam-overlay`). `SteamworksSettings`(앱 ID, 응답 대기 시간), `SteamCallbackWaiter`
- Firebase 공통 초기화 `FirebaseVendor`(Vendors/Firebase, Firebase Unity SDK가 있을 때만)와 WebGL용 Firebase JS 브리지 `FirebaseWebBridge`, `FirebaseWeb.jslib`(Vendors/FirebaseWeb)
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)
- Steam 어셈블리는 빌드 대상이 Windows일 때만 컴파일한다(`UNITY_STANDALONE_WIN`). Steamworks.NET이 WebGL 대상에서 자기 코드를 끄므로 에디터 대상이 WebGL이면 컴파일 오류가 났다
- 설정 창 **게임 어셈블리 참조**(`GameAssemblyLinker`): 게임 asmdef에 고른 카테고리의 Core와 서비스, 공통 두 어셈블리(고르면 가짜 서버까지)를 넣는다. 있는 참조와 GUID 참조는 그대로 둔다
- 패키지 의존성 `com.unity.modules.unitywebrequest`: WebGL Firebase 브리지가 설정 파일을 읽는 데 쓴다. 빈 프로젝트에서 모듈이 없으면 컴파일 오류가 났다(조합 컴파일 all)
- 공통 이벤트 이름 `content_downloaded`와 설정 창 카테고리 `content`(리소스)
- `PlatformServicesConfig.FallbackProfile`: 설정 에셋이 없거나 현재 빌드 대상 칸이 비었을 때 쓸 프로필. 테스트 씬 샘플처럼 프로필을 들고 다니는 곳이 넣는다
- 빌드 처리기 `ConfigBuildStrip`: 빌드 동안만 설정 에셋에서 빌드 대상이 아닌 플랫폼 칸과 에디터 칸을 비운다. 다른 플랫폼의 SDK 설정 에셋(예: Windows 빌드의 AdMob 설정)이 빌드에 들어가 실행 때 "스크립트 없음" 오류가 나던 문제. 끝나면 되돌리고, 실패로 못 되돌렸으면 다음 에디터 로드 때 되돌린다
- Steam 오버레이 열림과 닫힘을 로그로 남긴다(멈춤 상태와 `AppLifecycle.ActiveSeconds`)

### 게임팀이 할 일
- 없음 (첫 버전)
