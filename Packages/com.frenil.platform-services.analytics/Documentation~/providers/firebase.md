# Firebase Analytics (`firebase`)

> 상태: 검증함 (2026-11-25, Firebase Unity SDK 14.2.0, BlueStacks Android 9). 동의 뒤 `stage_cleared`가 `firebase: Sent`, logcat `FA-SVC`에 `Logging event: … name=stage_cleared`와 업로드. DebugView 화면은 보지 않았다.

공통 이벤트를 Firebase Analytics로 보낸다. 설치, 프로젝트 만들기, `google-services.json`은 계정 패키지의 [Firebase 계정 매뉴얼](../../../com.frenil.platform-services.auth/Documentation~/providers/firebase.md)과 같다(분석만 쓰면 `com.google.firebase.app`과 `com.google.firebase.analytics`만 설치한다).

## 지원 범위

- 플랫폼: Android. 에디터에서는 SDK가 아무것도 보내지 않는다(호출은 성공한다).
- 이름: 공통 이름을 그대로 쓴다. 규칙은 `FirebaseNameRule`(영문자로 시작, 40자 이하, `firebase_`, `google_`, `ga_` 접두어 금지)이고 설정 창과 테스트가 스키마를 검사한다.
- 파라미터: 문자열은 그대로, 정수와 bool(0, 1)은 long, 실수는 double.
- 수집 동의(6.2): 동의 전에는 `SetAnalyticsCollectionEnabled(false)`로 SDK 자동 수집(첫 실행, 화면 보기 등)도 끈다. 동의하면 켠다.
- `LogEvent`는 결과를 돌려주지 않는다. 보낸 것으로 보고 성공한다. 실제 도착은 DebugView에서 본다.

## 설치

계정 매뉴얼의 설치와 같다.

## 계정과 키

계정 매뉴얼과 같다. 콘솔에서 Google Analytics 사용을 켠 프로젝트여야 한다(프로젝트를 만들 때 묻는다).

## 프로젝트 설정

계정 매뉴얼과 같다.

## 활성화

1. 설정 창에서 Firebase Analytics가 **설치됨**인지 본다(심볼 `PS_SDK_FIREBASE_APP`, `PS_SDK_FIREBASE_ANALYTICS`).
2. Android 프로필의 분석 제공사에 `firebase`를 더한다. 분석은 여러 제공사로 동시에 보내므로 `local-log`와 함께 둬도 된다.

## 동작 확인 (검증함 2026-11-25, 3번 DebugView 화면은 `[미검증]`)

DebugView 없이 확인하려면 `adb shell setprop log.tag.FA-SVC VERBOSE` 뒤 logcat에서 `Logging event`와 `Uploading data`를 본다.

1. 기기에서 디버그 모드를 켠다: `adb shell setprop debug.firebase.analytics.app <패키지 이름>`.
2. 앱을 실행하고 수집에 동의한 뒤 분석 창 ▸ 정상 보내기.
3. Firebase 콘솔 ▸ Analytics ▸ DebugView에 이벤트와 파라미터가 몇 초 안에 보인다.
4. 끌 때: `adb shell setprop debug.firebase.analytics.app .none.`

## 함께 쓸 때

- 계정 `firebase`와 Firebase 초기화를 같이 쓴다.
- `local-log`, `fake`와 동시에 보낸다. Firebase만 실패해도 나머지는 보낸다(6.2).

## 문제 해결

| 증상 | 원인 | 해결 |
|---|---|---|
| DebugView에 아무것도 없다 | 디버그 모드를 켜지 않았거나 동의 전이다 | 위 `setprop`을 하고 앱을 다시 시작한다. 분석 창에서 동의 상태를 본다 |
| 이름 규칙 경고 | 공통 이름이 Firebase 규칙에 맞지 않는다 | 스키마 이름을 바꾸거나 매핑 표에서 Firebase 이름을 따로 준다 |
| `FIREBASE_INIT` | 계정 매뉴얼의 같은 항목 | |

## 제거

프로필에서 `firebase`를 뺀다. 계정도 Firebase를 쓰지 않으면 패키지를 지운다(계정 매뉴얼).
