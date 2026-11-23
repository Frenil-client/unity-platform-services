# Changelog

## [0.1.0] - 미출시

### 추가
- `IAchievementService`: 달성, 진행도 보고와 증가, 반영 대기와 `SyncAsync`, 개발용 초기화, 달성 알림
- 순수 로직(`Achievements.Core`): `AchievementLedger`(진행도는 줄지 않고 목표에서 멈춤, 달성은 한 번, 반영 대기 표시, 플랫폼 상태 합치기), `AchievementDefinition`(공통 ID, 목표, 플랫폼 이름)
- `AchievementService`: 기기 기록 먼저, 플랫폼 반영 실패·지연(10초)은 대기로 남기고 다시 보냄, 초기화 때 다른 기기 달성 합치기, 사용자별 기록, 공통 이벤트 `achievement_unlocked`
- `PlatformAchievements.Configure`, `AchievementTableAsset`, 기록 저장소(파일, 메모리)
- 가짜 업적 플랫폼 `fake`(`FakeAchievementProvider`, `FakeAchievementPlatform`)
- 설정 창 업적 제공사 목록

### 게임팀이 할 일
- 없음 (첫 버전)
