# Firebase 계정 (`firebase`)

> 상태: 검증함 (2026-11-25, Unity 6000.3.9f1, Firebase Unity SDK 14.2.0 .tgz, BlueStacks Android 9). 익명 로그인(uid 28자, 앱을 다시 켜도 같은 uid). AdMob 25.5.0, Yandex 8.6.0, Unity IAP와 Gradle 충돌 없음.

Firebase Authentication의 익명 로그인으로 게임 계정을 만든다. 분석(`analytics/firebase`)과 같은 Firebase 초기화(`Frenil.PlatformServices.Vendors.Firebase`)를 쓴다.

## 지원 범위

- 플랫폼: Android. 에디터(Windows)에서도 Firebase Auth 데스크톱 구현으로 로그인된다 `[확인]`.
- 창 없는 로그인: Firebase가 기억한 사용자가 있으면 그대로, 없으면 익명 사용자를 만든다. 창 있는 로그인도 지금은 같다(Google 계정 연결은 선택 범위, SPEC 14).
- 토큰은 Firebase ID 토큰(1시간). 만료되면 `GetCredentialAsync(forceRefresh: true)`로 새로 받는다(서비스가 한 번 재시도한다, 6.1).
- 로그아웃하면 익명 사용자는 되찾을 수 없다. 다음 로그인은 새 사용자다.

## 설치

Firebase Unity SDK는 UPM 패키지(.tgz)로 설치한다. `.unitypackage`로 넣으면 `versionDefines`가 심볼을 잡지 못한다.

1. [Google APIs for Unity 보관소](https://developers.google.com/unity/archive)에서 같은 버전의 `com.google.firebase.app`, `com.google.firebase.auth`(분석도 쓰면 `com.google.firebase.analytics`) .tgz를 받는다. 의존하는 `com.google.external-dependency-manager`는 이 프로젝트에 이미 있다.
2. 저장소 밖이나 무시되는 폴더(예: `LocalPackages/`, `.gitignore`에 추가)에 둔다. 용량이 커서 커밋하지 않는다.
3. **Window ▸ Package Manager ▸ + ▸ Install package from tarball**로 차례로 넣는다. manifest에는 `"com.google.firebase.auth": "file:../LocalPackages/com.google.firebase.auth-<버전>.tgz"`처럼 남는다.

## 계정과 키

- Google 계정으로 [Firebase 콘솔](https://console.firebase.google.com/)에서 프로젝트를 만든다(무료 Spark 요금제).
- **Authentication ▸ 로그인 방법 ▸ 익명**을 켠다.
- **프로젝트 설정 ▸ 앱 추가 ▸ Android**: 패키지 이름은 Player Settings의 Android 패키지 이름. 받은 `google-services.json`을 `Assets/` 아래에 둔다.
- `google-services.json`은 공개해도 되는 식별자지만 저장소에는 넣지 않는다(SPEC 11: Jenkins Credentials). `.gitignore`에 넣는다.

## 프로젝트 설정

- Firebase 에디터 도구가 `google-services.json`으로 `Assets/Plugins/Android/FirebaseApp.androidlib`과 `Assets/StreamingAssets/google-services-desktop.json`을 만든다. 둘 다 생성물이라 커밋하지 않는다.
- Android 해석: External Dependency Manager ▸ Android Resolver ▸ Force Resolve. AdMob, Yandex, Unity IAP와 Gradle 충돌은 없었다(14.2.0). EDM이 `Assets/Plugins/Android/`에 `mainTemplate.gradle`, `settingsTemplate.gradle`, `gradleTemplate.properties`와 `Assets/GeneratedLocalRepo/`를 만든다. Firebase 의존성이 들어 있어 SDK가 없는 클론과 CI를 깨뜨리므로 커밋하지 않는다.
- `google-services.json`에는 **Player Settings의 기본 패키지 이름이 들어 있어야 한다.** 테스트 앱은 빌드 동안만 `.platformtest`를 붙이므로(`AppBuild`), 콘솔에 두 패키지를 모두 등록하고 둘 다 든 파일을 받는다. 기본 이름이 없으면 에디터 도구가 batchmode에서 경고 없이 `FirebaseApp.androidlib`을 만들지 않고, 앱은 `FIREBASE_INIT`(`Failed to read Firebase options`)로 실패한다.
- SDK보다 `google-services.json`을 먼저 넣었다면 파일을 다시 저장해(수정 시각 갱신) 다시 임포트되게 한다.

## 활성화

1. 설정 창에서 Firebase 계정이 **설치됨**인지 본다(심볼 `PS_SDK_FIREBASE_APP`, `PS_SDK_FIREBASE_AUTH`).
2. Android 프로필의 계정 제공사를 `firebase`로 바꾼다.

## 동작 확인 (검증함 2026-11-25)

1. Android 기기(또는 BlueStacks)에 개발 빌드를 설치하고 실행한다.
2. logcat에 `Firebase initialized (project <프로젝트 ID>)`, 계정 창 ▸ 로그인 결과에 Firebase uid(28자)와 `anonymous`.
3. Firebase 콘솔 ▸ Authentication ▸ 사용자에 익명 사용자가 하나 생긴다. 앱을 다시 실행해도 같은 uid다.

## 함께 쓸 때

- 분석 `firebase`와 Firebase 초기화를 같이 쓴다. `CheckAndFixDependenciesAsync`는 한 번만 돈다.
- 계정은 단일 제공사 카테고리다.

## 문제 해결

| 오류 코드 | 원인 | 해결 |
|---|---|---|
| `FIREBASE_INIT` | `google-services.json`이 없거나 패키지 이름이 다르다 | 콘솔의 Android 앱 패키지 이름과 Player Settings를 맞추고 파일을 다시 받는다 |
| `MissingVersionCode` 등 `DependencyStatus` 이름 | Google Play 서비스가 없거나 오래됐다 | Play 서비스가 있는 기기나 에뮬레이터 이미지를 쓴다 |
| `NetworkRequestFailed` (Network) | 네트워크 없음 | 서비스가 지난 세션으로 오프라인 이어 쓰기를 한다(6.1) |
| `AdminRestrictedOperation` | 콘솔에서 익명 로그인을 켜지 않았다 | Authentication ▸ 로그인 방법 ▸ 익명 |

## 제거

프로필에서 `firebase`를 빼고, 분석도 Firebase를 쓰지 않으면 Package Manager에서 `com.google.firebase.*` 패키지를 지운다. 생성물(`FirebaseApp.androidlib`, `google-services-desktop.json`)도 지운다.
