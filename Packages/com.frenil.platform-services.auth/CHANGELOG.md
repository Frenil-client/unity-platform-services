# Changelog

## [0.1.0] - 미출시

### 추가
- `IAuthService`: 로그인 상태, 현재 사용자, 사용자 변경 이벤트, 로그인(창 있음·없음), 로그아웃, 제공사 토큰
- 로그인 흐름 `AuthService`: SDK 로그인 → 서버 검증 → 게임 사용자 ID → `PlatformServices.Player`. 초기화 때 자동 로그인
- 토큰 만료 시 새 토큰으로 한 번 재시도, 서버에 닿지 않으면 한 번 재시도 뒤 같은 계정의 만료 전 세션으로 오프라인 이어 쓰기
- 서버 거절(위조 토큰, 정지 계정) 시 로그인과 세션 삭제, 계정 바뀜 감지, 로그인 중 로그아웃 시 늦은 결과 버림, 연타 차단, 직접 로그아웃 뒤 자동 로그인 안 함
- `IAuthBackend`(로그인 검증), `AuthProviderBase`(SDK 로그인, 토큰, 로그아웃), `PlatformAuth.Configure`, 세션 저장소(파일, 메모리)
- 순수 로직(`Auth.Core`): `AuthSession`(세션 저장, Base64), `SessionPolicy`(없음, 사용 가능, 만료, 다른 계정)
- 가짜 계정 `fake`(`FakeAuthProvider`, `FakeAuthAccount`): 익명 자동 로그인, 창 취소, SDK 실패, 창 필요, 만료 토큰, 계정 바뀜
- 설정 창 계정 제공사 목록(`AuthProviderCatalog`)에 테스트용 `fake`
- 마지막 로그인 실패 사유 `LastSignInError`, 자동 로그인 중 로그아웃(자동 로그인 취소)
- 가짜 계정의 창 지연(`SignInDelaySeconds`)과 자동 로그인 지연(`SilentDelaySeconds`) 분리
- 로그인, 계정 바뀜, 오프라인 이어 쓰기 때 공통 이벤트 `login`을 내보낸다
- Steam 계정 제공사 `steam`(`SteamAuthProvider`): 인증 세션 티켓 발급, SteamID64와 Steam 닉네임. 앱 480용 티켓 확인 `SteamTicketCheckBackend`(BeginAuthSession), 매뉴얼 `Documentation~/providers/steam.md`
- Firebase 계정 제공사 `firebase`(Android, 익명 로그인)와 `firebase-web`(WebGL, Firebase JS). 매뉴얼 `firebase.md`, `firebase-web.md`
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)

### 게임팀이 할 일
- 없음 (첫 버전)
