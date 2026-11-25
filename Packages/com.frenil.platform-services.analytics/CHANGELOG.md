# Changelog

## [0.1.0] - 미출시

### 추가
- `IAnalyticsService`: 수집 동의(`SetConsent`, 저장), `Track`/`TrackAsync`(제공사별 결과), 동의 없어 버린 수, 매핑 검사
- 동시 전송 `AnalyticsService`: 동의 확인 → 스키마 검사 → 제공사별 이름 매핑 → 모든 제공사로 동시 전송. 한 제공사 실패·지연(제한 시간 5초)에도 나머지는 계속
- 사용자 ID를 `PlatformServices.Player`에서 받아 모든 제공사에 넘김, 공통 이벤트 통로(`PlatformEvents`) 수신
- `AnalyticsProviderBase`(전송, 이름 매핑, 이름 규칙, 사용자 ID, SDK 수집 켜고 끄기), `PlatformAnalytics.Configure`, `AnalyticsSchemaAsset`, 동의 저장소(파일, 메모리)
- 순수 로직(`Analytics.Core`): `AnalyticsSchema`(이름과 파라미터 검사, 공통 이벤트 정의), `EventMapping`(그대로·일부 제외·토큰 표), `FirebaseNameRule`, `MappingCheck`, `ConsentGate`
- 가짜 분석 `fake`, `fake-b`(`FakeAnalyticsProvider`): 초기화·전송 실패, 응답 없음, 지연, 매핑 누락, Firebase 이름 규칙
- 전송 결과 알림 `Tracked`(버림, 거절, 공통 이벤트 포함): 디버그 화면용
- 수집 동의를 서비스 초기화 전에도 읽고 저장한다(초기화 1단계에서 게임이 동의를 묻는다)
- 공통 이벤트를 Ready 뒤 기록자로 받는다. 초기화 전에 나간 공통 이벤트도 기록된다
- `local-log` 제공사: 분석 SDK가 없는 플랫폼(Windows/Steam)에서 JSON Lines 파일로 남긴다. 크기를 넘으면 한 세대 넘김, `EventLogLine`(순수 로직)
- 공통 이벤트 정의에 `achievement_unlocked`
- 공통 이벤트 정의에 `content_downloaded`(리소스)
- 설정 창 분석 제공사 목록(`AnalyticsProviderCatalog`)
- Firebase Analytics 제공사 `firebase`(Android)와 `firebase-web`(WebGL, GA4). 동의 전 자동 수집 끔
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)

### 게임팀이 할 일
- 없음 (첫 버전)
