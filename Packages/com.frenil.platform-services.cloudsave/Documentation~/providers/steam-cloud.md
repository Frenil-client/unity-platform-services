# Steam Cloud (`steam-cloud`)

> 상태: 쓰기, 읽기, 지우기를 에디터에서 검증함 (2026-11-24, 앱 480, Steamworks.NET 2025.165.0, Unity 6000.3.9f1). 테스트 씬 저장 창(Windows 빌드, `-profile Steam`)에서 저장, 불러오기, 클라우드에 남은 이전 저장(rev 1) 때문에 첫 저장이 `SAVE_CONFLICT`로 막히고 불러온 뒤 rev 2로 올라가는 것을 검증함 (2026-11-25). 실제 다른 PC에서 받기는 `[미검증]`.

저장 글자(봉투)를 슬롯마다 Steam Cloud 파일 하나에 쓴다(ISteamRemoteStorage). 설치, 앱 ID, 초기화는 계정 패키지의 [Steam 계정 매뉴얼](../../../com.frenil.platform-services.auth/Documentation~/providers/steam.md)과 같다.

## 지원 범위

- 플랫폼: Windows 64비트(Steam 클라이언트 필요), 에디터(Windows).
- 파일 이름: `ps_<사용자>_<슬롯>.sav`. Steam Cloud는 Steam 계정마다 따로지만, 같은 계정에서 게임 사용자가 바뀌어도 섞이지 않게 사용자를 넣는다.
- 쓰기는 Steam의 기기 캐시에 바로 쓰고, 업로드는 Steam이 게임을 끝낼 때 한다. 다른 기기의 저장은 다음 실행 때 Steam이 받아 둔다.
- 충돌 규칙, 기기 사본과 백업, 형식 변환은 서비스가 한다(6.5). 제공사는 읽고 쓰기만 한다.

## 설치

계정 매뉴얼의 설치와 같다.

## 계정과 키

- 자기 앱이면 Steamworks 파트너 사이트 ▸ Steam Cloud에서 용량(바이트, 파일 수)을 정한다.
- 480은 Valve가 정한 작은 용량을 쓴다. 시작할 때 콘솔에 `Steam Cloud quota 남은/전체 bytes`가 나온다.
- 사용자가 Steam ▸ 설정 ▸ 클라우드를 끄면 기기 캐시에만 남는다(쓰기는 성공한다). `SteamCloudSaveProvider.IsCloudEnabled`로 본다.

## 프로젝트 설정

설정 에셋은 `SteamworksSettings`(계정과 같은 에셋)다. 없으면 480.

## 활성화

Windows 프로필의 저장 제공사를 `steam-cloud`로 바꾼다. 저장은 단일 제공사 카테고리다(`fake`, `local-file`과 함께 넣지 않는다).

## 동작 확인

1. Steam을 켜고 테스트 씬을 Play 한다.
2. 저장 창 ▸ 저장 → 불러오기. 결과의 제공사가 `steam-cloud`다.
3. Steam 기기 캐시 `Steam\userdata\<계정 ID>\480\remote\`에 `ps_…_<슬롯>.sav`가 생긴다.

검증함 (2026-11-24, Steam 클라이언트와 앱 480, 에디터 PlayMode 테스트 `SteamProviderTests`): 한글이 든 저장 글자를 쓰고 같은 값으로 읽음, 지운 뒤 읽으면 없음(null). 계정과 앱의 Steam Cloud가 켜져 있었다.

## 함께 쓸 때

계정 `steam`, 업적 `steam`과 Steamworks 초기화를 같이 쓴다.

## 문제 해결

| 오류 코드 | 원인 | 해결 |
|---|---|---|
| `STEAM_WRITE` | 용량 초과 등으로 `FileWrite`가 실패했다(메시지에 남은 용량) | 저장 크기를 줄인다. 서비스는 기기 사본을 남기고 업로드 대기로 둔다 |
| `STEAM_READ` | 읽은 바이트 수가 파일 크기와 다르다 | 다시 읽는다. 계속되면 Steam ▸ 게임 속성 ▸ 파일 무결성 확인 |
| `STEAM_NOT_INITIALIZED` | Steamworks 초기화 전이다 | 계정 매뉴얼의 초기화 오류를 먼저 본다 |

## 제거

프로필에서 `steam-cloud`를 빼고 `local-file`(기기 저장)로 바꾼다. 이미 Steam Cloud에 있는 파일은 남는다.
