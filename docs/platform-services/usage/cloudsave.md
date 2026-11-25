# 저장 (cloudsave)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.cloudsave` · 서비스 `ICloudSaveService` · 제공사 fake, local-file, steam-cloud

저장은 **항상 기기 사본에 먼저** 쓰고, 클라우드 제공사면 이어서 올립니다. 저장마다 형식 버전, 저장 버전, 시각, 기기, 사용자, 체크섬을 붙여 깨진 파일, 다른 기기의 더 새 저장, 같은 버전 충돌, 예전 형식을 가려냅니다. 제공사는 하나만 씁니다.

## 연결

```csharp
var format = new SaveFormat(2)
    .AddMigration(1, json => UpgradeV1ToV2(json));                     // 이전 형식을 한 단계씩 변환
PlatformCloudSave.Configure(format);
PlatformCloudSave.Service.ConflictHandler = AskWhichToKeepAsync;        // 같은 버전에 다른 내용일 때
```

## 저장과 불러오기

![저장 사용](diagrams/cloudsave.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「저장 사용」 페이지

## 사용

```csharp
var save = PlatformCloudSave.Service;

var loaded = await save.LoadAsync("main");
if (!loaded.IsSuccess) { ShowError(loaded.Error); return; } // 로드 실패 상태로 저장하지 않는다
state = loaded.Value == null ? NewGame() : Parse(loaded.Value.Payload);

var written = await save.SaveAsync("main", ToJson(state));
if (!written.IsSuccess && written.Error.SdkCode == "SAVE_CONFLICT")
{
    loaded = await save.LoadAsync("main");   // 다른 기기 저장을 먼저 받는다
    if (!loaded.IsSuccess) { ShowError(loaded.Error); return; }
    state = loaded.Value == null ? NewGame() : Parse(loaded.Value.Payload);
}

var uploaded = await save.SyncAsync();       // 업로드 대기를 지금 올림(설정 화면의 "지금 동기화")
```

| 결과 | 뜻 |
|---|---|
| `SaveData.Source` | 어디서 읽었는지(`Local` 기기 사본, `Cloud` 클라우드) |
| `SaveData.Offline` | 클라우드에 닿지 않아 기기 사본으로 읽음 |
| `SaveData.MigratedSteps` | 이전 형식에서 몇 단계 변환했는지 |
| `SAVE_CORRUPT` | 사본, 백업, 클라우드 모두 쓸 수 없음 |

- 사본은 사용자별 폴더에 둡니다. 저장에 적힌 사용자 ID가 다르면 클라우드 사본도 없는 것으로 봅니다.
- 같은 서비스의 저장 작업은 한 번에 하나씩 처리합니다.
- 저장, 불러오기, 동기화로 슬롯 내용이 바뀌면 `SlotChanged`가 옵니다.

제공사별 SDK 연결: [`Documentation~/providers`](../../../Packages/com.frenil.platform-services.cloudsave/Documentation~/providers) · 테스트 씬 시나리오 11개: [테스트 씬](../test-scene.md#카테고리별-창)
