# Frenil Platform Services - Testing

가짜 서버와 실패 시나리오. 개발과 테스트에서만 쓴다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

카테고리별 부분은 해당 카테고리 패키지가 설치돼 있을 때만 컴파일된다 (`versionDefines`).

| 부분 | 어셈블리 | 필요한 카테고리 |
|---|---|---|
| 광고 보상 가짜 서버 `FakeAdRewardBackend` | `Frenil.PlatformServices.Testing.Ads` | `com.frenil.platform-services.ads` |

## FakeAdRewardBackend

- 시청 ID로 한 번만 지급한다. 같은 시청 ID가 다시 오면 "이미 지급됨"(`AlreadyGranted`)과 지급 내역을 돌려준다.
- 주입: `FailBeforeProcessCount`(처리 전 실패), `LoseResponseCount`(지급은 하고 응답 유실), `ResponseDelaySeconds`, `DailyLimitPerPlayer`, `RejectAll`.
- 서버 상태는 메모리에만 있다. 앱 재시작 시나리오는 같은 인스턴스를 두고 클라이언트(`AdRewardClaimer`)만 새로 만들어 재현한다.

실제 서버 구현이 아니다. 클라이언트의 재시도, 대기열, 중복 방지 흐름을 확인하는 용도다.
