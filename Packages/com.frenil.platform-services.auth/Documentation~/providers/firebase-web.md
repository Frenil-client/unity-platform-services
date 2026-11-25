# Firebase 웹 (`firebase-web`, 계정과 분석)

> 상태: 검증함 (2026-11-25, Unity 6000.3.9f1, Firebase JS 10.14.1). 로컬 웹 서버에서 초기화(`analytics True`), 익명 로그인(uid 28자, 브라우저 IndexedDB에 기억), 분석 이벤트 전송을 오류 없이 확인했다. GA4 DebugView 표시와 GitHub Pages 도메인은 아직 보지 않았다. 설정 파일이 없을 때 `firebase-web`만 빠지고 나머지 제공사가 동작하는 것도 확인함 (2026-11-24).

WebGL에서 Firebase JS SDK(compat)로 익명 로그인(계정 `firebase-web`)과 GA4 이벤트(분석 `firebase-web`)를 한다. 두 제공사는 공통 패키지의 `Vendors/FirebaseWeb`(`FirebaseWeb.jslib`, `FirebaseWebBridge`)을 같이 쓴다. 분석 패키지의 매뉴얼도 이 문서다.

## 지원 범위

- 플랫폼: WebGL. 에디터와 다른 플랫폼에서는 초기화가 `NotSupported`(`FIREBASE_WEB_PLATFORM`)로 끝나 제공사 목록에서 빠진다.
- SDK: 처음 초기화 때 `https://www.gstatic.com/firebasejs/10.14.1/`에서 `firebase-app-compat.js`, `firebase-auth-compat.js`, (`measurementId`가 있으면) `firebase-analytics-compat.js`를 받는다. 버전은 `FirebaseWebBridge.SdkVersion`.
- 계정: 브라우저가 로그인을 기억한다(IndexedDB). 같은 브라우저로 다시 열면 같은 uid. 로그아웃하면 다음 로그인은 새 익명 사용자다.
- 분석: 이름 규칙은 Android Firebase와 같다(`FirebaseNameRule`). 수집 동의 전에는 수집을 끈다.

## 설치

설치할 패키지가 없다. 계정, 분석 패키지에 들어 있다.

## 계정과 키

1. [Firebase 콘솔](https://console.firebase.google.com/)의 프로젝트(Android와 같은 프로젝트) ▸ 프로젝트 설정 ▸ 앱 추가 ▸ 웹.
2. 등록하면 나오는 `firebaseConfig` 객체를 JSON으로 `Assets/StreamingAssets/firebase-web-config.json`에 저장한다(따옴표가 있는 JSON이어야 한다).

```json
{ "apiKey": "…", "authDomain": "<프로젝트>.firebaseapp.com", "projectId": "<프로젝트>", "appId": "1:…:web:…", "measurementId": "G-…" }
```

3. Authentication ▸ 로그인 방법 ▸ 익명을 켠다. Authentication ▸ 설정 ▸ 승인된 도메인에 GitHub Pages 도메인(`<계정>.github.io`)을 더한다. `localhost`는 기본으로 있다.
4. 이 파일은 커밋하지 않는다(`.gitignore`에 있다). Jenkins는 Credentials(`firebase-web-config`, Secret file)에서 빌드 전에 이 자리로 복사한다.

`apiKey`는 비밀 키가 아니라 프로젝트 식별자다. 그래도 저장소에는 두지 않고(SPEC 11), 콘솔에서 API 키의 HTTP 리퍼러를 Pages 도메인으로 제한한다.

## 프로젝트 설정

- WebGL 템플릿은 기본 그대로 쓴다. 스크립트는 브리지가 런타임에 넣는다.
- GitHub Pages는 압축 헤더를 줄 수 없으므로 빌드는 gzip + 압축 풀기 대체(decompressionFallback)로 한다(`AppBuild` WebGL).

## 활성화

WebGL 프로필(`Assets/PlatformServices/Profiles/WebGL.asset`)에서:

- 분석: `local-log`와 `firebase-web`이 들어 있다. 설정 파일이 없으면 `firebase-web`만 초기화에 실패하고 나머지는 계속 보낸다.
- 계정: 기본은 `fake`다. 설정 파일을 넣었으면 `firebase-web`으로 바꾼다(계정은 단일 제공사).

## 동작 확인 (검증함 2026-11-25, 5번 DebugView는 `[미검증]`)

1. 설정 파일을 넣고 WebGL로 테스트 앱을 빌드한다: `Unity -batchmode -buildTarget WebGL -executeMethod ProjectBuild.Editor.AppBuild.Player -app platform-test`.
2. `Builds/WebGL/PlatformTest`를 로컬 웹 서버로 연다(예: `python -m http.server`). `file://`로는 열리지 않는다.
3. 브라우저 콘솔에 `Firebase JS 10.14.1 initialized (project …, analytics True)`.
4. 계정 창 ▸ 로그인 → uid(28자), `anonymous`. 새로고침해도 같은 uid.
5. 분석 창에서 동의 → 정상 보내기. GA4 ▸ 관리 ▸ DebugView(브라우저 확장 Google Analytics Debugger를 켠 상태)에 이벤트가 보인다.

## 함께 쓸 때

- 결제는 `web-sim`(웹 결제 흉내), 저장은 `local-file`(IndexedDB에 쓰는 `persistentDataPath`)과 함께 쓴다.
- Android의 `firebase`와는 다른 제공사다. 같은 Firebase 프로젝트를 써도 된다.

## 문제 해결

| 오류 코드 | 원인 | 해결 |
|---|---|---|
| `FIREBASE_WEB_CONFIG` | 설정 파일이 없거나 JSON이 아니다 | 위 2번. 키 이름과 값에 따옴표가 있어야 한다 |
| `FIREBASE_WEB_LOAD` | CDN 스크립트를 받지 못했다(오프라인, 차단 확장) | 네트워크와 광고 차단 확장을 본다 |
| `auth/configuration-not-found` (`signUp` 400 `CONFIGURATION_NOT_FOUND`) | 콘솔에서 Authentication을 한 번도 시작하지 않았다 | Authentication ▸ 시작하기를 누른 뒤 위 3번 |
| `auth/operation-not-allowed` | 익명 로그인을 켜지 않았다 | 위 3번 |
| `auth/unauthorized-domain` | 승인된 도메인에 없다 | 위 3번 |
| `auth/network-request-failed` (Network) | 네트워크 없음 | 서비스가 오프라인 이어 쓰기를 한다(6.1) |
| `FIREBASE_WEB_NO_ANALYTICS` | 설정에 `measurementId`가 없다 | 콘솔 ▸ 프로젝트 설정 ▸ 통합 ▸ Google Analytics를 켜고 설정을 다시 받는다 |

## 제거

프로필에서 `firebase-web`을 빼고 설정 파일을 지운다. 코드는 제공사를 고르지 않으면 쓰이지 않는다.
