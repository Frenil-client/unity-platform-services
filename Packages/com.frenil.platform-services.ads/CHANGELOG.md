# Changelog

## [0.1.0] - 미출시

### 추가
- `IAdService` (보상형), 우선순위 대체 조합(`AdService`), 시청 ID(`AdWatchId`)
- 가짜 제공사 `fake`, `fake-a`, `fake-b`와 `FakeAdSettings`
- AdMob, Unity Ads, AppLovin 제공사 어셈블리 (SDK가 있을 때만 컴파일)
- AdMob 어댑터(`AdMobAdProvider`, Google Mobile Ads Unity 플러그인 11.x)와 `AdMobSettings`(앱 ID, 광고 위치별 광고 단위 ID, 테스트 광고 강제)
- 설정 창 AdMob 확장: GoogleMobileAdsSettings 연결, 앱 ID 불일치 경고와 반영, 테스트 ID 채우기, 검사
- 엣지케이스 처리: 불러오기 시간 제한(`AdsModule.LoadTimeoutSeconds`), 표시 중복 거절, 만료 광고 재로드, 고유 시청 ID
- `RewardedShowTracker`: 보상·닫힘 콜백 순서, 늦은 보상 허용 시간, 닫힘 누락 감시, 메인 스레드 전달 (AdMob·fake 공용)
- 보상 지급: `AdRewardClaimer`, `IAdRewardBackend`, `RewardClaimQueue`(디스크 대기열, 자동 재시도, Pending, 재처리), `PlatformAds.ConfigureRewards`, `PlatformAds.ClaimRewardAsync`
- fake 제공사 시나리오 추가: 불러오기 콜백 누락, 표시 시간, 닫힌 뒤 보상 지연, 닫힘 누락, 다른 스레드 콜백, 고정 SDK 값, 만료

### 변경
- `AdWatchId.Create`에 클라이언트 고유값 인자 추가 (SDK 값이 고유하지 않아도 시청 ID가 고유하다)
- AdMob 어댑터가 `RaiseAdEventsOnUnityMainThread`(11.x 사용 중단) 대신 `MainThread.Post`를 쓴다

### 게임팀이 할 일
- 없음 (첫 버전)
