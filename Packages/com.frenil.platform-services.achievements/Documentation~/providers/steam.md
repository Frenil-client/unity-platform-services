# Steam 업적 (`steam`)

> 상태: 업적 읽기, 달성 기록(StoreStats 확인), 모두 초기화를 에디터에서 검증함 (2026-11-24, 앱 480, Steamworks.NET 2025.165.0, Unity 6000.3.9f1). 테스트 씬 업적 창(Windows 빌드, `-profile Steam`)에서 달성, 진행도, 없는 업적(`ACH_UNKNOWN`), 동기화, 초기화를 검증함 (2026-11-25). 창은 fake가 아니면 플랫폼 쪽 진행도 열을 숨기고 시나리오를 막는다. Steam 알림 표시는 `[미검증]`.

지금 Steam 계정의 업적을 읽고 달성을 기록한다. 설치, 앱 ID, Steamworks 초기화는 계정 패키지의 [Steam 계정 매뉴얼](../../../com.frenil.platform-services.auth/Documentation~/providers/steam.md)과 같다.

## 지원 범위

- 플랫폼: Windows 64비트(Steam 클라이언트 필요), 에디터(Windows).
- Steam 업적은 달성 여부만 있다. 진행도(`progress < target`)는 기기 기록에만 두고, 달성할 때 `SetAchievement` → `StoreStats`를 보낸다.
- 다른 기기 달성: 초기화 때 Steam이 받아 둔 업적 상태를 읽어 기기 기록에 합친다(6.6).
- 480에는 Spacewar 업적 5개만 있다(예: `ACH_WIN_ONE_GAME`). 이름은 Steam 클라이언트 ▸ Spacewar ▸ 업적이나 `FetchAsync` 결과(표가 비었을 때)로 본다.

## 설치

계정 매뉴얼의 설치와 같다(`com.rlabrecque.steamworks.net` 한 줄).

## 계정과 키

- 자기 앱이면 Steamworks 파트너 사이트 ▸ 통계 및 업적에 업적을 등록하고 API 이름을 게임 업적의 `PlatformId`로 쓴다.
- 480처럼 등록할 수 없으면 `SteamAchievementsSettings`의 표로 게임 업적을 Spacewar 업적에 묶는다.

## 프로젝트 설정

설정 에셋 `SteamAchievementsSettings`(Create ▸ Frenil ▸ Platform Services ▸ Steam ▸ Steam Achievements Settings):

| 항목 | 값 |
|---|---|
| Steamworks | 계정 제공사와 같은 `SteamworksSettings`(비우면 480) |
| Mappings | 게임 업적의 `PlatformId` → Steam API 이름. 표에 없으면 `PlatformId`를 그대로 쓴다 |

## 활성화

Windows 프로필의 업적 제공사를 `steam`으로 바꾸고 `SteamAchievementsSettings`를 연결한다.

## 동작 확인

1. Steam을 켜고 테스트 씬을 Play 한다.
2. 업적 창 ▸ 달성. Steam 알림 "업적 달성"이 뜨고(Windows 빌드, 오버레이), Steam 클라이언트 ▸ Spacewar ▸ 업적에 표시된다.
3. 업적 창 ▸ 모두 초기화(개발용)로 되돌린다. Spacewar 업적은 다른 개발자와 공유되지 않는다(계정마다 따로).

검증함 (2026-11-24, Steam 클라이언트와 앱 480, 에디터 PlayMode 테스트 `SteamProviderTests`): Spacewar 업적 5개 읽기, `ACH_WIN_ONE_GAME` 달성 → 다시 읽으면 달성, 진행도만(0/1)은 Steam에 보내지 않음, 없는 이름은 `STEAM_UNKNOWN_ACHIEVEMENT`, 모두 초기화 뒤 미달성.

## 함께 쓸 때

계정 `steam`, 저장 `steam-cloud`와 Steamworks 초기화를 같이 쓴다. 업적은 단일 제공사 카테고리다.

## 문제 해결

| 오류 코드 | 원인 | 해결 |
|---|---|---|
| `STEAM_UNKNOWN_ACHIEVEMENT` | 그 API 이름의 업적이 앱에 없다 | 표(Mappings)를 고치거나 파트너 사이트에 등록한다 |
| `STEAM_STATS_TIMEOUT` | 초기화 때 받는 업적 상태가 오지 않았다 | Steam 연결을 본다. 서비스는 반영 대기로 남기고 다음에 다시 보낸다 |
| `STEAM_STORE_TIMEOUT` | `StoreStats` 응답(UserStatsStored_t)이 없다 | 반영 대기로 남는다(6.6) |
| `STEAM_NOT_RUNNING` | Steam이 꺼져 있다 | 계정 매뉴얼 참고 |

## 제거

프로필에서 `steam`을 빼면 업적은 미지원(`IsSupported == false`)이 된다. SDK 제거는 계정 매뉴얼과 같다.
