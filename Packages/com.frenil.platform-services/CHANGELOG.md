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

### 게임팀이 할 일
- 없음 (첫 버전)
