# Frenil Platform Services - Auth

계정 카테고리. 플랫폼 계정에 묶이므로 제공사는 하나만 쓴다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 1단계(세션 저장과 판단 규칙, 로그인 흐름, fake 제공사, 가짜 서버, EditMode 테스트) 완료. 2단계(샘플 테스트 씬의 계정 창과 엣지케이스 시나리오) 완료. Steam 제공사 완료(에디터에서 앱 480 검증). Firebase는 다음 단계.

## 제공사

| ID | SDK | 플랫폼 | 상태 |
|---|---|---|---|
| `fake` | 없음 | 전체 | 익명 자동 로그인, 창 취소, SDK 실패, 창 필요, 토큰 만료, 계정 바뀜을 재현한다 |
| `firebase` | Firebase Unity SDK (UPM .tgz) | Android | 어댑터만 (익명 로그인, `[미검증]`). [매뉴얼](Documentation~/providers/firebase.md) |
| `firebase-web` | Firebase JS SDK 10.14.1 (CDN) | WebGL | 브리지와 어댑터 (익명 로그인, `[미검증]`). [매뉴얼](Documentation~/providers/firebase-web.md) |
| `steam` | Steamworks.NET | Windows | 구현 (AppID 480, 인증 세션 티켓, 에디터 검증). 480용 티켓 확인 `SteamTicketCheckBackend`. [매뉴얼](Documentation~/providers/steam.md) |

## 흐름

```
SignInAsync(interactive)
 1. AuthProviderBase.SignInAsync     SDK 로그인 → 제공사 사용자 ID와 토큰
 2. IAuthBackend.VerifyLoginAsync    서버가 토큰을 검증하고 게임 사용자 ID를 준다 (처음이면 새로 만듦)
 3. 세션 저장 → CurrentUser → PlatformServices.Player.SetPlayerId → UserChanged
```

- **자동 로그인**: 초기화 때 창 없는 로그인(`interactive: false`)을 한 번 한다. 지난 로그인 복원, 익명 로그인, Steam 자동 로그인이 여기에 해당한다. 창이 필요하면(`INTERACTION_REQUIRED`) 로그아웃 상태로 두고 게임이 로그인 버튼을 보여 준다. 자동 로그인 실패는 초기화 실패가 아니다.
- **서버 검증은 반드시 거친다**: SDK 로그인만으로는 사용자 ID를 정하지 않는다.
- **토큰 만료**(`Backend`, `TOKEN_EXPIRED`): 새 토큰으로 한 번만 다시 보낸다.
- **서버에 닿지 않음**(`Network`): 한 번 다시 보낸다. 그래도 안 되면, 같은 계정의 만료 전 세션이 있으면 **오프라인으로 이어 쓴다**(`CurrentUser.IsOffline`). 다시 `SignInAsync`를 부르면 서버 확인을 시도한다.
- **서버 거절**(`Backend`: 위조 토큰, 정지 계정): 남은 로그인과 저장된 세션을 지운다. 오프라인 이어 쓰기에도 쓰지 않는다.
- **계정 바뀜**: SDK 쪽 사용자가 저장된 세션과 다르면(다른 Steam 계정 등) 지난 세션을 쓰지 않고 새로 확인한다. 오프라인이어도 다른 계정의 세션으로 이어 쓰지 않는다.
- **로그인 중 로그아웃**: 늦게 온 결과는 버리고 `Cancelled`로 끝난다.
- **연타**: 로그인 중 다시 부르면 `NotReady`.
- **자동 로그인 중 로그아웃**: 제공사 초기화가 끝나면 서비스 초기화(자동 로그인)가 끝나기 전에도 로그아웃할 수 있다. 자동 로그인은 취소되고 초기화는 성공으로 끝난다.
- **자동 로그인 실패 사유**: `LastSignInError`에 남는다. 앱 시작 때 정지 계정(`BANNED`) 안내처럼 게임이 이유를 보여 줄 때 읽는다. 로그인에 성공하면 지운다.
- **직접 로그아웃**: 다음 실행에서 자동 로그인하지 않는다. 로그인 버튼으로 다시 로그인하면 자동 로그인이 돌아온다.
- 로그인 창이 떠 있는 동안(`interactive: true`)은 제한 시간을 두지 않는다. 창 없는 로그인은 15초, 서버 검증은 10초.

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Auth.Core`, `Frenil.PlatformServices.Auth`를 참조한다.

```csharp
// 시작 때 한 번 (서비스 초기화 전)
PlatformAuth.Configure(myAuthBackend);                  // IAuthBackend 구현
var auth = PlatformAuth.Service;
auth.UserChanged += user => RefreshAccountUi(user);     // 로그인, 로그아웃, 계정 바뀜, 오프라인 → 서버 확인
await PlatformServices.InitializeAsync();               // 계정이 먼저 초기화되고 자동 로그인까지 한다

if (auth.CurrentUser == null)
{
    if (auth.LastSignInError?.SdkCode == "BANNED") ShowBannedNotice();
    ShowLoginButton();
}
else if (auth.CurrentUser.IsOffline) ShowToast("오프라인으로 시작합니다.");

// 로그인 버튼
var result = await auth.SignInAsync();
if (result.IsSuccess) StartGame(result.Value.PlayerId);
else if (result.Error.Kind == ErrorKind.Cancelled) { /* 안내 없음 */ }
```

로그인하면 `PlatformServices.Player.PlayerId`가 채워져 광고 보상과 결제 지급이 그 사용자 ID를 쓴다. 광고와 결제 패키지는 계정 패키지를 참조하지 않는다.

## 서버가 지켜야 할 것 (`IAuthBackend`)

- 토큰을 검증하고 제공사 사용자 하나에 게임 사용자 ID 하나를 묶는다. 같은 제공사 사용자가 다시 오면 같은 ID를 준다(응답이 유실돼 다시 와도 사용자가 둘 생기지 않는다).
- 거절은 `Backend`(`INVALID_TOKEN`, `BANNED`), 만료는 `Backend`(`TOKEN_EXPIRED`), 통신 문제는 `Network`.
- `ExpiresInSeconds`: 서버 세션 유효 시간. 이 안에서는 서버에 닿지 않아도 오프라인으로 이어 쓴다.

개발과 테스트에는 `com.frenil.platform-services.testing`의 `FakeAuthBackend`를 쓴다.
