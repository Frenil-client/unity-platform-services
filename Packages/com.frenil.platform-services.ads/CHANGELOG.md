# Changelog

## [0.1.0] - 미출시

### 추가
- `IAdService` (보상형), 우선순위 대체 조합(`AdService`), 시청 ID(`AdWatchId`)
- 가짜 제공사 `fake`, `fake-a`, `fake-b`와 `FakeAdSettings`
- AdMob, Yandex Mobile Ads 제공사 어셈블리 (SDK가 있을 때만 컴파일). Unity Ads(직접 연동 지원 종료)와 AppLovin MAX(신규 퍼블리셔 가입 중단)는 넣지 않았다
- AdMob 어댑터(`AdMobAdProvider`, Google Mobile Ads Unity 플러그인 11.x)와 `AdMobSettings`(앱 ID, 광고 위치별 광고 단위 ID, 테스트 광고 강제)
- 설정 창 AdMob 확장: GoogleMobileAdsSettings 연결, 앱 ID 불일치 경고와 반영, 테스트 ID 채우기, 검사
- Yandex 어댑터(`YandexAdProvider`, Yandex Mobile Ads Unity 플러그인 8.x)와 `YandexAdsSettings`(광고 위치별 광고 단위 ID, 데모 광고 강제). 에디터에서는 광고 표시 미지원이라 초기화에서 빠진다
- 설정 창 Yandex 확장: 데모 ID 채우기, Android Target API 31 이상 검사
- 엣지케이스 처리: 불러오기 시간 제한(`AdsModule.LoadTimeoutSeconds`), 표시 중복 거절, 만료 광고 재로드, 고유 시청 ID
- `RewardedShowTracker`: 보상·닫힘 콜백 순서, 늦은 보상 허용 시간, 닫힘 누락 감시, 메인 스레드 전달 (AdMob·fake 공용)
- 보상 지급: `AdRewardClaimer`, `IAdRewardBackend`, `RewardClaimQueue`(디스크 대기열, 자동 재시도, Pending, 재처리), `PlatformAds.ConfigureRewards`, `PlatformAds.ClaimRewardAsync`
- fake 제공사 시나리오 추가: 불러오기 콜백 누락, 표시 시간, 닫힌 뒤 보상 지연, 닫힘 누락, 다른 스레드 콜백, 고정 SDK 값, 만료
- 진단: `IAdService.GetProviderStatuses`(제공사별 초기화·광고 위치·준비 상태), `IAdUnitDebugOverride`(개발 빌드에서 실행 중에만 광고 단위 ID를 바꿔 실제 SDK 오류로 대체를 확인)

### 변경
- `AdWatchId.Create`에 클라이언트 고유값 인자 추가 (SDK 값이 고유하지 않아도 시청 ID가 고유하다)
- AdMob 어댑터가 `RaiseAdEventsOnUnityMainThread`(11.x 사용 중단) 대신 `MainThread.Post`를 쓴다
- 서버가 보상 지급을 확인하면 공통 이벤트 `ad_reward_granted`를 내보낸다
- `PlatformAds.ConfigureRewards`가 지난 실행에서 남은 보상을 스스로 다시 보낸다(로그인할 때, 사용자가 바뀔 때, 이미 로그인했으면 다음 프레임). `autoProcessPending: false`로 끌 수 있다. `ProcessPendingAsync`는 이미 돌고 있으면 그것을 기다려 결과를 돌려준다
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)

### 게임팀이 할 일
- 없음 (첫 버전)
