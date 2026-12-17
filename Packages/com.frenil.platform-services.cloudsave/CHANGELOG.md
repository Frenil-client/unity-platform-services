# Changelog

## [0.2.0] - 미출시

### 고침
- 본 파일이 깨져 백업으로 불러온 뒤 본 파일을 고칠 때, 성한 백업이 깨진 본 파일로 바뀌던 문제. 고친 뒤 다음 저장 전에 한 번 더 깨지면 `SAVE_CORRUPT`가 났다. 클라우드 사본을 고른 경우, 충돌에서 로컬을 고른 경우, 불러오기 없이 저장한 경우도 같았다
- 본 파일이나 백업을 읽다 예외(잠금 등)가 나면 깨진 것이나 없는 것으로 보던 문제. 성한 최신 저장 위에 백업을 덮거나, 백업 진행을 버린 새 저장을 만들 수 있었다. 이제 불러오기와 저장은 파일을 건드리지 않고 `SAVE_IO`로 실패한다
- 충돌에서 로컬을 고른 뒤 다시 저장하다 실패하면, 기기에 없는 새 버전을 클라우드에 올리던 문제. 이제 `SAVE_IO`로 실패한다
- 동기화 중 본 파일을 읽지 못하면 업로드 대기 표시를 지우던 문제. 이제 표시를 남기고 다음 동기화 때 다시 한다
- 불러오기 중 사본 갱신이 실패하면 예외가 `Result` 밖으로 나가던 문제. 이제 경고를 남기고 고른 데이터를 돌려준다. 다음 저장이 다시 고친다

### 추가
- `SaveData.RestoredFromBackup`: 이번 불러오기에서 백업을 골랐다. 마지막 저장의 진행이 빠졌을 수 있으니 유저에게 알린다
- `ISlotStore.Repair`: 백업을 그대로 두고 본 파일만 바꾼다
- 실제 파일(`FileSlotStore`) 테스트와 읽기, 복구 쓰기 실패 주입 테스트

### 게임팀이 할 일
- `ISlotStore`를 직접 구현했다면 `Repair`를 추가한다. 본 파일만 원자적으로 바꾸고 백업은 건드리지 않는다
- 불러오기 결과의 `RestoredFromBackup`이 true면 유저에게 알린다(선택)

## [0.1.0] - 미출시

### 추가
- `ICloudSaveService`: 슬롯 저장·불러오기·삭제, 업로드 대기와 `SyncAsync`, 충돌 질문(`ConflictHandler`), 슬롯 변경 알림
- 순수 로직(`CloudSave.Core`): `SaveEnvelope`(형식 버전, 저장 버전, 시각, 기기, 사용자, 체크섬), `SaveConflictRule`(높은 저장 버전, 같은 버전에 다른 내용이면 묻기), `SaveFormat`(이전 형식 변환, 미래 형식 거부)
- `CloudSaveService`: 기기 사본(임시 파일 → 바꿔 끼움, 백업)과 클라우드 비교, 다른 기기의 더 새 저장은 덮어쓰지 않음, 오프라인 저장은 다음 동기화 때 업로드, 사용자별 분리
- 기기 사본 저장소 `FileSlotStore`, `MemorySlotStore`, 기기 ID `CloudSaveDevice`
- `local-file` 제공사(기기 저장), 가짜 클라우드 `fake`(`FakeCloudSaveProvider`, `FakeCloud`: 오프라인, 쓰기 실패, 응답 없음, 지연, 다른 기기 저장)
- 설정 창 저장 제공사 목록, 매뉴얼 `Documentation~/providers/local-file.md`
- Steam Cloud 제공사 `steam-cloud`(`SteamCloudSaveProvider`): ISteamRemoteStorage 파일 읽기, 쓰기, 지우기. 매뉴얼 `Documentation~/providers/steam-cloud.md`
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)

### 게임팀이 할 일
- 없음 (첫 버전)
