# 로컬 파일 기록 (`local-log`)

> 상태: EditMode 테스트로 파일 기록, 크기 넘김, 사용자 ID, 동의 전 미기록 확인함. 테스트 씬에서 다른 제공사와 함께 동시 전송 확인함 (2026-11-23).

분석 SDK가 없는 플랫폼에서 이벤트를 파일로 남긴다. 데스크톱용 Firebase Analytics가 없어 Windows(Steam) 빌드에서 쓴다. 다른 분석 제공사와 함께 적용해도 된다(동시 전송).

## 설치

SDK가 없다. 분석 패키지에 들어 있어 항상 컴파일된다. 설정 창의 분석 카테고리에서 `local-log`를 체크하면 프로필에 등록된다.

## 기록 형식

`Application.persistentDataPath/PlatformServices/analytics/events.jsonl`에 한 줄에 이벤트 하나(JSON Lines)를 쓴다.

```json
{"time":"2026-11-23T08:15:02.120Z","user":"player-1a2b","event":"purchase_completed","params":{"product_id":"gem_100","provider":"fake","recovered":false}}
```

- `time`은 UTC, `user`는 게임 사용자 ID(로그아웃이면 `null`).
- 파라미터는 이름순이다. 같은 이벤트는 같은 모양의 줄이 된다.
- 동의, 스키마, 매핑을 통과한 이벤트만 받으므로 동의 전 이벤트는 파일에도 남지 않는다.

## 설정 (`LocalLogAnalyticsSettings`, 선택)

| 항목 | 기본값 | 설명 |
|---|---|---|
| 파일 이름 | `events.jsonl` | 위 폴더 아래 이름 |
| 최대 크기(KB) | 1024 | 넘으면 지금 파일을 `.1`로 옮기고 새로 쓴다. 한 세대만 남긴다 |
| 콘솔에도 찍기 | 끔 | 개발 빌드에서 `Debug.Log`로도 한 줄씩 |

설정 에셋을 연결하지 않으면 기본값을 쓴다.

## 실패

파일을 쓸 수 없으면(디스크 가득, 권한) 그 이벤트는 `Sdk`(`LOCAL_LOG_IO`)로 실패하고 다른 제공사 전송은 계속된다.

## 확인 방법

- 테스트 씬의 분석 창이 마지막 몇 줄을 보여 준다.
- Windows: `%USERPROFILE%\AppData\LocalLow\<회사>\<제품>\PlatformServices\analytics\events.jsonl`.
