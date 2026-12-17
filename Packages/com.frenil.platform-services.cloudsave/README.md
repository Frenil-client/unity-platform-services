# Frenil Platform Services - Cloud Save

저장 카테고리. 슬롯 이름으로 게임 데이터(글자)를 저장하고 불러온다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 저장 형식(버전, 체크섬, 백업), 충돌 규칙, 형식 변환, 기기 사본 + 클라우드 흐름, `local-file`, 가짜 클라우드 `fake`, EditMode 테스트, 테스트 씬 저장 창. Steam Cloud 제공사(에디터에서 앱 480 검증).

## 제공사

| ID | SDK | 플랫폼 | 상태 |
|---|---|---|---|
| `local-file` | 없음 | 전체 | 기기 안에만 저장. Android, WebGL 기본 |
| `fake` | 없음 | 전체 | 가짜 클라우드(Steam Cloud 자리). 오프라인, 쓰기 실패, 응답 없음, 지연, 다른 기기 저장 흉내 |
| `steam-cloud` | Steamworks.NET | Windows | 구현 (ISteamRemoteStorage 파일, 에디터 검증). [매뉴얼](Documentation~/providers/steam-cloud.md) |

저장 원본이 둘이면 충돌 규칙이 복잡해지므로 단일 제공사 카테고리다.

## 흐름

```
SaveAsync(slot, payload)
 1. 클라우드를 읽어 이 기기가 모르는 더 새 저장이 있으면 덮어쓰지 않고 NotReady(SAVE_CONFLICT)
 2. 기기 사본에 쓴다(임시 파일 → 바꿔 끼움, 이전 파일은 .bak) + 업로드 대기 표시
 3. 클라우드에 올리면 표시를 지운다. 못 올리면(오프라인, 실패) 다음 동기화(초기화, SyncAsync) 때 다시

LoadAsync(slot)
 1. 사본을 읽는다. 체크섬이 맞지 않으면 백업을 읽고, 백업은 그대로 둔 채 본 파일만 고친다(RestoredFromBackup)
    사본을 읽지 못하면(잠금 등) 아무것도 쓰지 않고 Sdk(SAVE_IO)
 2. 클라우드를 읽는다(제한 시간 10초). 닿지 않으면 사본만 쓴다(Offline)
 3. 저장 버전(Revision)이 높은 쪽. 같은 버전에 내용이 다르면 ConflictHandler로 묻는다
 4. 형식 변환: 이전 형식은 변환해서 돌려주고, 미래 형식은 NotSupported(SAVE_FUTURE_FORMAT)
```

- 저장은 사용자(`PlatformServices.Player`)마다 따로 둔다. 한 기기에서 계정을 바꿔도 섞이지 않고, 다른 사용자 저장은 쓰지 않는다.
- 같은 서비스의 저장 작업은 한 번에 하나씩 한다. 같은 저장 폴더를 서비스 여러 개나 프로세스 여러 개가 함께 쓰는 경우는 지원하지 않는다.
- 충돌을 물을 곳(`ConflictHandler`)이 없으면 나중에 저장한 쪽을 쓰고 개발 빌드에서 경고한다.
- 충돌에서 이 기기 것을 고르면 새 버전으로 다시 올려 다음에 또 묻지 않는다.

## 저장 파일

`persistentDataPath/PlatformServices/cloudsave/<사용자>/<슬롯>.sav`. 한 파일에 형식 버전, 저장 버전, 저장 시각(UTC), 기기 ID, 사용자 ID, 체크섬(FNV-1a, 깨짐 검사용)과 Base64 게임 데이터가 들어 있다. 클라우드에도 같은 글자를 저장한다. 기기 ID는 처음 실행 때 만든 무작위 값이다(기기 고유 ID를 쓰지 않는다).

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.CloudSave.Core`, `Frenil.PlatformServices.CloudSave`를 참조한다.

```csharp
// 시작 때 한 번 (서비스 초기화 전). 저장 구조를 바꿀 때마다 버전을 올리고 이전 버전 변환을 등록한다.
PlatformCloudSave.Configure(new SaveFormat(2)
    .AddMigration(1, v1 => ConvertV1ToV2(v1)));
await PlatformServices.InitializeAsync();

var save = PlatformCloudSave.Service;
save.ConflictHandler = async conflict => await AskUserAsync(conflict.Local, conflict.Cloud); // KeepLocal 또는 UseCloud

var loaded = await save.LoadAsync("main");
if (loaded.IsSuccess && loaded.Value != null) Apply(loaded.Value.Payload);

var saved = await save.SaveAsync("main", JsonUtility.ToJson(state));
if (!saved.IsSuccess && saved.Error.SdkCode == "SAVE_CONFLICT") { /* 다시 불러와 고르게 한다 */ }
```

## 오류

| 코드 | 범주 | 뜻 |
|---|---|---|
| `SAVE_CONFLICT` | NotReady | 클라우드에 다른 기기의 더 새 저장이 있다. 먼저 불러온다 |
| `SAVE_FUTURE_FORMAT` | NotSupported | 이 게임보다 새 형식. 게임 업데이트 안내 |
| `SAVE_MIGRATION` | Sdk | 형식 변환 단계가 없거나 실패 |
| `SAVE_CORRUPT` | Sdk / Network | 사본이 깨졌고 백업도, 닿는 클라우드 사본도 없다 |
| `SAVE_IO` | Sdk | 기기 사본을 읽거나 쓸 수 없다(잠금, 디스크 가득, 권한) |
