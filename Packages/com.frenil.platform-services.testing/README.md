# Frenil Platform Services - Testing

카테고리 적용 확인용(선택). 가짜 서버와 실패 시나리오, 카테고리별 엣지케이스 테스트 씬(샘플)이 들어 있다. 출시 코드에는 넣지 않고, 카테고리 적용을 확인할 필요가 없으면 받지 않는다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

카테고리별 부분은 해당 카테고리 패키지가 설치돼 있을 때만 컴파일된다 (`versionDefines`).

| 부분 | 어셈블리 | 필요한 카테고리 |
|---|---|---|
| 광고 보상 가짜 서버 `FakeAdRewardBackend` | `Frenil.PlatformServices.Testing.Ads` | `com.frenil.platform-services.ads` |
| 결제 가짜 서버 `FakePurchaseBackend` | `Frenil.PlatformServices.Testing.Purchase` | `com.frenil.platform-services.purchase` |
| 로그인 검증 가짜 서버 `FakeAuthBackend` | `Frenil.PlatformServices.Testing.Auth` | `com.frenil.platform-services.auth` |

## FakeAdRewardBackend

- 시청 ID로 한 번만 지급한다. 같은 시청 ID가 다시 오면 "이미 지급됨"(`AlreadyGranted`)과 지급 내역을 돌려준다.
- 주입: `FailBeforeProcessCount`(처리 전 실패), `LoseResponseCount`(지급은 하고 응답 유실), `ResponseDelaySeconds`, `DailyLimitPerPlayer`, `RejectAll`.
- 서버 상태는 메모리에만 있다. 앱 재시작 시나리오는 같은 인스턴스를 두고 클라이언트(`AdRewardClaimer`)만 새로 만들어 재현한다.

실제 서버 구현이 아니다. 클라이언트의 재시도, 대기열, 중복 방지 흐름을 확인하는 용도다.

## FakePurchaseBackend

- 주문 생성 때 한정 상품의 남은 수량을 검사하고 확보한다(`SetStock`). 품절은 `Backend`(`SOLD_OUT`).
- 거래 ID로 한 번만 지급하고, 같은 거래 ID가 다시 오면 "이미 지급됨"과 지급 내역을 돌려준다.
- 가짜 영수증 검증: 영수증에 거래 ID가 없으면 `Backend`(`INVALID_RECEIPT`). `RejectReceipts`로 모두 거절.
- 주입: `FailOrderCount`(주문 실패), `FailBeforeProcessCount`(지급 처리 전 실패), `LoseResponseCount`(지급은 하고 응답 유실), `ResponseDelaySeconds`.
- "앱 재시작"은 이 서버와 결제 패키지의 가짜 스토어(`FakeStore`), 디스크 저장소를 그대로 두고 결제 서비스만 새로 만들어 재현한다.

## FakeAuthBackend

- 제공사 사용자 하나에 게임 사용자 ID 하나(`player-0001` …)를 묶는다. 처음 보면 새로 만들고 `IsNewPlayer`를 돌려준다.
- 가짜 계정 제공사의 토큰(`fake-token|사용자ID|번호[|expired]`)을 검증한다: 사용자가 다르면 `INVALID_TOKEN`, 만료 표시면 `TOKEN_EXPIRED`. 다른 제공사 토큰은 형식 검사 없이 통과시킨다.
- 주입: `Offline`(계속 닿지 않음), `FailBeforeProcessCount`, `LoseResponseCount`, `ResponseDelaySeconds`, `RejectTokens`(`INVALID_TOKEN`), `Ban(playerId)`(`BANNED`), `SessionLifetimeSeconds`(오프라인 이어 쓰기 기준, 기본 7일). `ResetScenario`는 주입한 실패와 정지를 끄고 사용자 묶음은 남긴다.
- "앱 재시작"은 이 서버와 계정 패키지의 가짜 SDK 상태(`FakeAuthAccount`), 세션 저장소를 그대로 두고 계정 서비스만 새로 만들어 재현한다.

## 샘플: Platform Services Test

일곱 카테고리의 엣지케이스를 골라 재현하는 테스트 씬(광고 20, 결제 18, 계정 15, 분석 12, 저장 11, 업적 8, 리소스 9 시나리오).

1. Package Manager ▸ 이 패키지 ▸ **Samples** ▸ `Platform Services Test` ▸ **Import**.
2. UISystem은 꼭 필요하다(없으면 샘플 코드를 컴파일하지 않고 콘솔에 알린다). 카테고리는 설치된 것만 쓴다: 없는 카테고리는 테스트 화면에서 버튼이 꺼지고 "미설치 · 카테고리 적용 필요"로 나오며, 나중에 설치하면 다시 컴파일되어 켜진다. **Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 설치**가 빠진 UISystem과 카테고리를 한꺼번에 설치한다.
3. 가져온 폴더의 `Scenes/PlatformServicesTest.unity`를 열고 Play.

- 프로젝트 설정 에셋에 현재 빌드 대상 프로필이 없으면 샘플의 `PlatformServicesTest` 프로필(fake 제공사)을 쓴다(`PlatformServicesConfig.FallbackProfile`).
- UISystem 부팅 설정(`Resources/UIBootstrap`)이 없으면 샘플 폴더에 만든다. 이미 있으면 그 프리팹 공급원에 샘플의 `SampleUIPrefabTable`을 넣는다.

자세한 내용은 샘플 안 `README.md`.