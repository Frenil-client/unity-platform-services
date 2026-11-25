# 계정 (auth)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.auth` · 서비스 `IAuthService` · 제공사 fake, steam, firebase, firebase-web

SDK 로그인(Steam 티켓, Firebase ID 토큰 등) 결과를 **게임 서버가 검증한 뒤** 게임 사용자 ID를 정합니다. 정해진 ID는 `PlatformServices.Player`에 들어가고, 광고 보상과 결제가 이 값을 씁니다. 제공사는 하나만 씁니다.

## 연결

```csharp
PlatformAuth.Configure(myServer);                       // IAuthBackend: 토큰 검증 → 게임 사용자 ID
PlatformAuth.Configure(myServer, autoSignIn: false);    // 로그인 화면을 먼저 보여 주려면
```

## 로그인 흐름

![계정 사용](diagrams/auth.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「계정 사용」 페이지

## 사용

```csharp
var auth = PlatformAuth.Service;
auth.UserChanged += user => RefreshUi(user);          // 로그인, 로그아웃, 계정 바뀜

if (auth.CurrentUser == null)
{
    var result = await auth.SignInAsync();             // 창 있는 로그인
    if (!result.IsSuccess && result.Error.Kind != ErrorKind.Cancelled) ShowError(result.Error);
}

var token = await auth.GetProviderTokenAsync();        // 게임 서버 API에 따로 넘길 제공사 토큰
await auth.SignOutAsync();                             // 저장 세션도 지움
```

| 결과 | 뜻 | 게임이 할 일 |
|---|---|---|
| 성공, `IsOffline == false` | 서버가 확인함 | 진행 불러오기 |
| 성공, `IsOffline == true` | 서버에 닿지 않아 지난 세션으로 이어 씀 | 그대로 진행. 다음 로그인 때 서버가 다시 확인 |
| `Cancelled` | 로그인 창을 닫음, 로그인 중 로그아웃 | 안내 없이 끝 |
| `NotReady` | 로그인이 이미 진행 중 | 버튼 연타 무시 |
| `Network` | 서버에 닿지 않고 쓸 세션도 없음 | 다시 시도 안내 |
| `Backend` | 위조 토큰, 정지 계정 | 안내하고 로그인 화면 |

- 자동 로그인이 실패한 이유는 `LastSignInError`에 남습니다.
- 이미 로그인해 있으면 `SignInAsync`는 지금 사용자를 그대로 돌려줍니다. 계정을 바꾸려면 먼저 로그아웃합니다.
- SDK 사용자가 저장 세션과 다르면(다른 Steam 계정 등) 세션을 쓰지 않고 새로 확인합니다.

제공사별 SDK 연결: [`Documentation~/providers`](../../../Packages/com.frenil.platform-services.auth/Documentation~/providers) · 테스트 씬 시나리오 15개: [테스트 씬](../test-scene.md#카테고리별-창)
