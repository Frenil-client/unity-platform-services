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

### 게임팀이 할 일
- 없음 (첫 버전)
