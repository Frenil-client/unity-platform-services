# 테스트 씬: 카테고리별 기능과 실패 상황 재현

[← README](../../README.md) · [Lobby Flow 플랫폼 기능](../lobby-flow/lobby-demo.md) · [Lobby Flow 콘텐츠 업데이트](../lobby-flow/content-update.md) · [카테고리 사용법](usage/README.md)

테스트 씬은 게임이 아니라 **카테고리를 붙인 뒤 확인하는 도구**입니다. 설치한 카테고리마다 창이 하나씩 열리고, 창에서 기능을 직접 호출하거나 엣지케이스 시나리오를 골라 그 상황을 재현합니다. 시나리오는 fake 제공사, 가짜 서버, 시간 값을 바꿔 "응답 유실", "콜백 누락", "결제 직후 앱 종료" 같은 상황을 만듭니다.

같은 씬을 실제 제공사 프로필로 빌드하면 AdMob, Unity IAP, Firebase, Steam 같은 실제 SDK가 같은 창의 버튼으로 동작합니다.

<img src="media/test-scene-android.png" width="720" alt="Android 테스트 앱 첫 화면: 광고 admob > yandex, 결제 unity-iap, 계정 firebase, 분석 fake > fake-b > local-log > firebase, 저장 local-file, 업적 fake, 리소스 addressables">

위 화면은 BlueStacks에서 실행한 Android 테스트 앱입니다. Firebase를 확인하려고 Android 프로필의 계정과 분석에 `firebase`를 넣은 빌드라 커밋된 프로필과 조금 다릅니다. 카테고리마다 지원 여부, 상태, 적용된 제공사(우선순위 순서)가 나옵니다.

## 화면 구성

카테고리를 누르면 창이 열립니다. 창은 세 칸입니다.

| 칸 | 내용 |
|---|---|
| 왼쪽 | 서비스 상태(지원, 상태, 제공사, 사용자 ID), 기능 버튼, 마지막 결과 |
| 가운데 | 엣지케이스 시나리오 목록. 고르면 상황을 적용하고 순서와 기대 결과를 보여 줌 |
| 오른쪽 | 실행 기록(최신이 위) |

<img src="media/test-analytics-android.png" width="720" alt="분석 창: 동의 뒤 정상 이벤트를 보내 fake, fake-b, local-log, firebase 네 곳 모두 Sent">

분석 창에서 수집에 동의하고 정상 이벤트를 보낸 결과입니다. 네 제공사에 동시에 보내고 제공사마다 결과가 따로 나옵니다. 이 빌드에서는 Firebase가 이벤트를 받아 서버로 올렸습니다(logcat `FA-SVC`).

## 카테고리별 창

| 카테고리 | 창에서 바로 하는 것 | 시나리오 | 대표 시나리오 |
|---|---|---|---|
| 광고 | 불러오기, 보기, 2번 연속 보기, 만료, 대기 보상 처리, 1·2순위 실패 켜기, 순위 바꾸기 | 20 | 1순위 표시 실패 → 같은 요청에서 2순위, 닫힘 콜백 누락(감시 5초), 지급 응답 유실, 확인 중에 앱 재시작, 일일 한도 |
| 결제 | 상품 구매, 같은 상품 2번 연속, 복구, 앱 재시작 흉내 | 18 | 결제 직후 앱 종료, 지급 뒤 구매 확정 실패, 한정 수량, 결제 창 연타, 웹 결제 탭을 닫음 / 돌아오지 않음 |
| 계정 | 로그인(창), 창 없이 로그인, 2번 연속, 로그아웃, 재시작, 서버 다시 연결 | 15 | 토큰 만료 1회, 오프라인 시작(저장 세션으로 이어 쓰기), 위조 토큰, 정지 계정, SDK 계정이 바뀜 |
| 분석 | 동의 / 거절 / 초기화, 정상·없는 이벤트·타입 틀림 보내기, 매핑 검사 | 12 | 동의 전 첫 실행, 한 제공사 전송 실패·응답 없음, 매핑 없음, Firebase 이름 규칙 위반 |
| 저장 | 저장, 불러오기, 동기화, 삭제, 충돌 선택 | 11 | 다른 기기가 더 새로 저장, 같은 버전 다른 내용(질문), 사본과 백업 모두 깨짐, 미래 형식, 이전 형식 변환 |
| 업적 | 달성, 진행도, 없는 업적, 동기화, 모두 초기화 | 8 | 오프라인 달성 → 다시 연결, 플랫폼 반영 거절, 다른 기기에서 달성, 진행도 줄어드는 보고 |
| 리소스 | 확인, 시작 콘텐츠 받기, 챕터 받기, 로드, 로드 중 닫기, 캐시 지우기 | 9 | 업데이트 있음, 오프라인(받아 둔 리소스 있음 / 첫 실행), 다운로드 중 끊김 → 이어 받기, 늦게 도착한 로드 결과 |

시나리오를 고르면 앱을 다시 시작한 것처럼 서비스를 다시 만듭니다. 그래서 "앱 재시작 뒤 자동 로그인", "지난 실행의 미지급 구매 복구" 같은 결과가 바로 나옵니다.

## 실제 제공사로 돌리기

같은 씬을 플랫폼마다 다른 프로필로 빌드합니다. 프로필은 `Assets/PlatformServices/Profiles`에 있고, 설정 에셋(`Resources/PlatformServicesConfig`)이 빌드 대상마다 하나씩 고릅니다.

| 프로필 | 광고 | 결제 | 계정 | 분석 | 저장 | 업적 | 리소스 |
|---|---|---|---|---|---|---|---|
| Windows | fake-a > fake | fake | fake | fake, fake-b, local-log | fake | fake | fake |
| Steam | fake-a > fake | fake | **steam** | fake, fake-b, local-log | **steam-cloud** | **steam** | fake |
| Android | **admob > yandex** | **unity-iap** | fake | fake, fake-b, local-log | local-file | fake | **addressables** |
| WebGL | fake-a > fake | **web-sim** | **firebase-web** | local-log, **firebase-web** | local-file | 없음 | 없음 |

굵은 글씨가 실제 SDK나 실제 저장소입니다. Windows 프로필은 시나리오를 모두 쓸 수 있게 전부 fake입니다.

- **fake가 아닌 제공사에서는 시나리오를 막습니다.** 시나리오는 가짜 SDK와 가짜 서버를 직접 조작하므로 실제 SDK에는 걸리지 않습니다. 계정, 업적, 저장, 리소스 창은 "fake가 아니라 시나리오를 적용할 수 없습니다"를 보여 주고, 가짜 플랫폼 진행도나 가짜 클라우드 내용 같은 fake 전용 표시를 숨깁니다. 버튼은 실제 제공사로 그대로 동작합니다.
- **광고는 실제 SDK로도 실패를 만들 수 있습니다.** 광고 창의 "1·2순위 실패"는 실제 SDK의 광고 단위 ID를 실행 중에만 없는 값으로 바꿔, AdMob이나 Yandex가 진짜 불러오기 오류를 돌려주게 합니다.

### 빌드

**Tools ▸ App Build**에서 고릅니다. 명령줄은 CI와 같습니다.

```powershell
ci/unity.ps1 -Name platform-test -BuildTarget Android -Arguments '-executeMethod','ProjectBuild.Editor.AppBuild.Player','-app','platform-test'
ci/unity.ps1 -Name platform-test-steam -BuildTarget StandaloneWindows64 -Arguments '-executeMethod','ProjectBuild.Editor.AppBuild.Player','-app','platform-test','-profile','Steam'
```

`-profile <이름>`은 빌드 동안만 설정 에셋의 그 플랫폼 칸을 바꿉니다. 결과는 `Builds/<플랫폼>/PlatformTest<프로필>`입니다. 빌드하는 동안에는 다른 플랫폼 프로필을 빌드에서 뺍니다(Windows 빌드에 Android SDK 설정 에셋이 들어가 "스크립트 없음" 오류가 나던 문제).

## 여는 방법

**이 저장소에서:** 테스트 씬은 testing 패키지의 샘플이 원본입니다. **Tools ▸ Platform Services ▸ 테스트 샘플 다시 가져오기**가 `Assets/Samples/`에 사본을 만듭니다(git에 올리지 않음). 사본을 고쳤으면 **테스트 샘플을 패키지에 되돌리기**로 원본에 반영합니다.

**다른 프로젝트에서:** `com.frenil.uisystem`과 `com.frenil.platform-services.testing`을 설치하고 Package Manager ▸ `Frenil Platform Services - Testing` ▸ **Samples** ▸ `Platform Services Test` ▸ **Import**. 설치한 카테고리의 창만 켜지고, 없는 카테고리는 "미설치 · 카테고리 적용 필요"로 꺼집니다. 프로젝트에 설정 에셋이 없으면 샘플 프로필(전부 fake)로 돕니다. 자세한 내용은 [샘플 README](../../Packages/com.frenil.platform-services.testing/Samples~/PlatformServicesTest/README.md)에 있습니다.

## 확인한 결과

| 환경 | 확인한 것 |
|---|---|
| 에디터, Windows 프로필 | 카테고리 창에서 시나리오를 눌러 기대한 실행 기록이 나오는지 확인(PlayMode로 버튼을 차례로 누름) |
| 빈 프로젝트, Git 주소 설치 | 샘플 가져오기 → 설치한 카테고리 창만 켜짐, 나머지 "미설치", 오류와 경고 없음 |
| BlueStacks, Android | AdMob·Yandex 테스트 광고와 양방향 우선순위 대체, Firebase 익명 로그인(다시 켜도 같은 uid)과 이벤트 업로드 |
| Windows 빌드, Steam 프로필 | Steam 티켓 로그인, 업적 달성과 진행도, Steam Cloud 저장(남은 이전 저장으로 충돌 → 불러온 뒤 저장), 오버레이 동안 시간 제한 멈춤 |
| WebGL, 로컬 웹 서버 | 웹 결제 흉내 지급과 구매 확정, Firebase JS 익명 로그인과 이벤트 전송 |

Steam 오버레이는 Steam 클라이언트로 실행할 때만 떴습니다. 확인 순서는 [직접 확인 시나리오](manual-check.md)에 있습니다.
