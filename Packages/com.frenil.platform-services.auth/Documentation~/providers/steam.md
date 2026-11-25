# Steam 계정 (`steam`)

> 상태: 초기화, 티켓 발급, 티켓 확인(`SteamTicketCheckBackend`)과 다른 SteamID 거절을 에디터에서 검증함 (2026-11-24, Steamworks.NET 2025.165.0, Steamworks SDK 1.65, Unity 6000.3.9f1).
> Windows 빌드(테스트 앱, `-profile Steam`)에서 로그인, 업적, Steam Cloud, 오버레이 멈춤을 검증함 (2026-11-25). 오버레이는 Steam 클라이언트로 실행할 때만 떴다(아래 5번).

Steam 클라이언트에 로그인한 계정을 게임 계정으로 쓴다. 업적(`achievements/steam`), Steam Cloud(`cloudsave/steam-cloud`)와 같은 Steamworks 초기화를 함께 쓴다.

## 지원 범위

- 플랫폼: Windows 64비트(Steam 클라이언트 필요), 에디터(Windows).
- 로그인 창이 없다. 창 있는 로그인과 창 없는 로그인 모두 지금 Steam 계정으로 인증 세션 티켓을 받는다.
- 로그아웃은 발급한 티켓만 거둔다. Steam 계정 자체에서 나갈 수는 없다.
- 앱 ID: Valve 공개 테스트 앱 480(Spacewar). 자기 앱이 없어 출시와 SteamPipe 업로드는 하지 않는다(SPEC 1.1).

## 설치

`Packages/manifest.json`에 한 줄을 넣는다. 설정 창(Platform Services ▸ 계정 ▸ Steam 계정)의 **SDK 설치**도 같은 일을 한다.

```json
"com.rlabrecque.steamworks.net": "https://github.com/rlabrecque/Steamworks.NET.git?path=/com.rlabrecque.steamworks.net#2025.165.0"
```

- 패키지에 `steam_api64.dll`이 들어 있다. 따로 받을 파일은 없다.
- 패키지가 설치되면 `versionDefines`가 `PS_SDK_STEAMWORKS`를 잡아 Steam 제공사 세 개와 공통 초기화(`Frenil.PlatformServices.Vendors.Steamworks`)가 컴파일된다.

## 계정과 키

- Steamworks 파트너 계정은 필요 없다. 아무 Steam 계정으로 Steam 클라이언트에 로그인해 두면 된다.
- 앱 ID는 설정 에셋 `SteamworksSettings`(Create ▸ Frenil ▸ Platform Services ▸ Steam ▸ Steamworks Settings)에 둔다. 에셋이 없으면 480.
- `steam_appid.txt`는 만들지 않아도 된다. 초기화 전에 환경 변수 `SteamAppId`, `SteamGameId`로 앱 ID를 알린다.
- 커밋하지 않을 파일: 없음(앱 ID는 공개 값이다).

## 프로젝트 설정

- 빌드 대상: Windows, x86_64. Steamworks.NET 어셈블리는 Android에도 컴파일되지만 플랫폼 서비스의 Steam 어셈블리는 에디터와 Windows 64비트에만 들어간다.
- Android 프로필에는 Steam 제공사를 넣지 않는다.

## 활성화

1. 설정 창에서 Steam 계정이 **설치됨**인지 본다(심볼 `PS_SDK_STEAMWORKS`).
2. Windows 프로필(`Assets/PlatformServices/Profiles/Windows.asset`)의 계정 제공사를 `steam`으로 바꾸고 `SteamworksSettings`를 연결한다.
3. 게임 서버 연결: `PlatformAuth.Configure(backend)`. 480으로 시험할 때는 `new SteamTicketCheckBackend(내 서버)`로 감싸 Steam이 티켓을 인정하는지 먼저 본다.

## 동작 확인

1. Steam 클라이언트를 켜고 로그인한다.
2. 에디터에서 Play 한다. 콘솔에 `Steamworks initialized (app 480, user 7656…)`가 나온다.
3. 계정 창 ▸ 로그인 (검증함 2026-11-25, Windows 빌드). 결과의 제공사 사용자 ID가 SteamID64(17자리, 7656…)이고 표시 이름이 Steam 닉네임이다.
4. Steam 클라이언트 친구 목록에 "Spacewar 플레이 중"이 보인다(에디터를 닫으면 사라진다).
5. 오버레이를 연다(기본 Shift+Tab, Steam ▸ 설정 ▸ 게임 중에서 바꿀 수 있다). 로그에 `Steam overlay opened (paused True, active time …)`, 닫으면 `closed (paused False, …)`가 나오고 두 시각이 같다(멈춘 동안 시간 제한이 흐르지 않음). 검증함 (2026-11-25, Windows 빌드 D3D12).
   - **오버레이는 Steam 클라이언트로 실행해야 뜬다.** 에디터와 실행 파일을 직접 실행한 경우(D3D12, D3D11, `steam_appid.txt` 모두)에는 뜨지 않았다. 480으로 시험할 때는 Steam ▸ 게임 추가 ▸ 비 Steam 게임 추가로 실행 파일을 넣어 실행한다.

검증함 (2026-11-24, Steam 클라이언트와 앱 480, 에디터 PlayMode 테스트 `SteamProviderTests`): SteamID64와 닉네임, 234바이트 티켓 발급, `SteamTicketCheckBackend`가 같은 SteamID 티켓을 `k_EAuthSessionResponseOK`로 인정, 다른 SteamID로 보낸 티켓을 `k_EBeginAuthSessionResultInvalidTicket`로 거절. 앱 480에서도 같은 클라이언트의 `BeginAuthSession`으로 자기 티켓을 확인할 수 있다.

## 함께 쓸 때

- 업적 `steam`, 저장 `steam-cloud`와 같은 Steamworks 초기화를 쓴다. 먼저 초기화되는 제공사가 한 번 초기화하고, 나머지는 결과를 같이 쓴다. 세 제공사의 앱 ID가 다르면 두 번째부터 `STEAM_APP_MISMATCH`로 실패한다.
- 계정은 단일 제공사 카테고리다. `fake`와 함께 넣지 않는다.

## 문제 해결

| 오류 코드 | 원인 | 해결 |
|---|---|---|
| `STEAM_NOT_RUNNING` (Network) | Steam 클라이언트가 꺼져 있다 | Steam을 켜고 로그인한 뒤 다시 실행한다 |
| `STEAM_INIT` (Sdk) | 앱 ID를 받지 못했거나 계정이 그 앱을 갖고 있지 않다 | 480은 누구나 쓸 수 있다. 다른 ID면 그 앱을 가진 계정인지 본다 |
| `STEAM_DLL` | `steam_api64.dll`을 찾지 못했거나 버전이 다르다 | 패키지를 다시 받는다. 빌드는 x86_64인지 본다 |
| `STEAM_OFFLINE` | Steam이 오프라인 모드다 | 서버 검증 없이 오프라인 이어 쓰기로 간다(6.1). 온라인으로 돌아오면 다시 로그인한다 |
| `STEAM_TICKET_TIMEOUT` | 티켓 응답(GetAuthSessionTicketResponse_t)이 오지 않았다 | `SteamworksSettings`의 응답 대기 시간을 늘리거나 Steam 연결을 본다 |
| `INVALID_TOKEN` (`SteamTicketCheckBackend`) | Steam이 티켓을 그 SteamID의 것으로 인정하지 않았다 | 티켓을 다른 사용자의 것으로 보냈는지, 거둔 티켓인지 본다 |

## 제거

1. 프로필에서 `steam` 제공사를 뺀다(업적, 저장도 Steam을 쓰면 함께 뺀다).
2. `Packages/manifest.json`에서 `com.rlabrecque.steamworks.net` 줄을 지운다. Steam 어셈블리는 심볼이 사라져 컴파일에서 빠진다.
