# Changelog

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
