# 기기 저장 (`local-file`)

> 상태: EditMode 테스트로 저장, 재시작 뒤 불러오기, 깨진 파일의 백업 복구, 사용자별 분리 확인함. 테스트 씬 저장 창에서 확인함 (2026-11-23). 실제 파일로 복구 뒤 백업 보존, 남은 `.tmp` 무시를 EditMode 테스트로 확인함(Windows 에디터, 2026-12-14). Android와 WebGL에서는 아직 확인하지 않았다.

클라우드 없이 기기 안에만 저장한다. Android(Firebase 저장소는 범위 밖)와 WebGL의 기본 제공사다.

## 설치

SDK가 없다. 저장 패키지에 들어 있어 항상 컴파일된다. 설정 창의 저장 카테고리에서 `local-file`을 체크하면 프로필에 등록된다.

## 동작

- 위치: `Application.persistentDataPath/PlatformServices/cloudsave/<사용자 ID>/<슬롯>.sav`. 로그인 전이면 `_guest` 폴더.
- 쓰기는 `.tmp`에 쓴 뒤 바꿔 끼운다. 이전 파일은 `.bak`으로 남는다. 본 파일이 깨지면 백업을 읽고, 백업은 그대로 둔 채 본 파일만 고친다(`File.Replace`에 백업 경로 없이). 남은 `.tmp`는 읽지 않고 다음 저장이 덮어쓴다.
- 업로드할 곳이 없으므로 `SaveWriteResult.Uploaded`는 항상 false이고 업로드 대기도 생기지 않는다.

## WebGL

`persistentDataPath`는 브라우저 IndexedDB에 붙어 있다. Unity 6은 파일을 쓴 뒤 IndexedDB 동기화를 스스로 하므로 jslib(`FS.syncfs`)를 따로 부르지 않는다. 새로고침 뒤 유지는 WebGL 빌드(M2)에서 확인한다.

## 확인 방법

- 테스트 씬의 저장 창이 지금 슬롯의 저장 버전과 사본·백업 상태를 보여 준다.
- Windows: `%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\PlatformServices\cloudsave\`.
