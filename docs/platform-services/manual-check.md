# 직접 확인 시나리오

플랫폼 서비스 패키지를 사람이 직접 눌러 확인하는 순서다. 자동 테스트(EditMode, PlayMode, 조합 컴파일)가 덮지 못하는 것, 또는 눈으로 봐야 하는 것만 모았다.
각 항목은 **할 일 → 기대 결과**다. 결과가 다르면 Console 로그와 화면을 남겨 둔다.

| 번호 | 무엇 | 필요한 것 | 시간 |
|---|---|---|---|
| A | 에디터 테스트 씬(fake 제공사, 엣지케이스) | Unity 에디터 | 20분 |
| B | Steam(앱 480) | Steam 클라이언트 로그인 | 15분 |
| C | WebGL 빌드 | WebGL Build Support 모듈 | 20분(빌드 포함) |
| D | 패키지 설치와 CI 스크립트 | PowerShell | 15분 |
| E | 휴대폰 광고 | Android 휴대폰, USB | 20분 |
| F | 아직 못 하는 것(계정이나 설정이 필요) | Firebase 프로젝트, GitHub 토큰 | - |

---

## A. 에디터 테스트 씬

준비: 테스트 씬을 연다. 원본은 testing 패키지 샘플(`Samples~/PlatformServicesTest`)이고, 이 프로젝트는 에디터를 켤 때 `Assets/Samples/Frenil Platform Services - Testing/0.1.0/Platform Services Test/`에 사본을 둔다(없으면 **Tools ▸ Platform Services ▸ 테스트 샘플 다시 가져오기**). `Scenes/PlatformServicesTest.unity`를 열고 Build Profiles의 플랫폼이 Windows인지 본다(Windows 프로필 = fake 제공사). Play.

### A-1. 시작 화면

| 할 일 | 기대 결과 |
|---|---|
| Play 직후 화면을 본다 | 제목에 "프로필 Windows". 광고·결제·계정·분석·저장·업적이 모두 "지원 · Ready"와 제공사 이름. 실행 기록에 "초기화 시작 → 로그인 사용자: player-… (fake:anon-…, anonymous) → 초기화 완료" |
| **전체 초기화**를 누른다 | 같은 결과가 다시 나온다(두 번 눌러도 오류 없음) |

### A-2. 광고 (창: 광고)

| 할 일 | 기대 결과 |
|---|---|
| 불러오기 → 보상형 표시 | "표시한 제공사 fake-a", 보상 지급(보석 증가), 실행 기록에 지급 확인 |
| 시나리오 목록에서 하나씩 적용 후 같은 순서 | 시나리오 설명대로 끝난다. 예: 1순위 실패 → `fake`가 대신 표시, 보상 콜백 누락 → 닫힘으로 끝나고 보상 없음, 지급 응답 없음 → `Pending` 뒤 다음 로그인 때 재전송 |
| 광고 표시 중 에디터를 다른 창으로 바꿨다가 1분 뒤 돌아온다 | 시간 제한에 걸리지 않는다(멈춘 시간은 빼고 잰다) |

### A-3. 결제 (창: 결제)

| 할 일 | 기대 결과 |
|---|---|
| 보석 100개 구매 | 마지막 결과 "지급됨 gem_100", 거래 ID, 구매 확정 "됨" |
| 같은 상품 2번 연속 | 두 번째는 막히거나 하나만 지급(중복 지급 없음) |
| 시나리오 "결제 직후 앱 종료" 적용 → 구매 → **앱 재시작 흉내** | 재시작 뒤 대기열에서 복구되어 한 번만 지급 |
| 시나리오 "서버 3회 실패" → 구매 | 확인 중 팝업 → 다시 시도로 지급 |
| 웹 결제 시나리오(탭 복귀, 돌아오지 않음, 20초 뒤 결제 등) | 카운터가 웹 결제용(페이지, 열린 주문, 조회 수)으로 바뀌고 시나리오 설명대로 끝난다 |

### A-4. 계정 (창: 계정)

| 할 일 | 기대 결과 |
|---|---|
| 로그아웃 → 로그인(창) | 새 게임 사용자 ID 또는 같은 계정이면 같은 ID |
| 앱 재시작 흉내 | 창 없이 자동 로그인, 같은 게임 사용자 ID |
| 시나리오 "서버에 닿지 않음" → 재시작 | 지난 세션으로 오프라인 이어 쓰기(offline 표시) |
| 시나리오 "토큰 만료" | 새 토큰으로 한 번 재시도 후 성공 |
| 시나리오 "정지 계정" | 로그인 실패, 저장된 세션 삭제 |

### A-5. 분석 (창: 분석)

| 할 일 | 기대 결과 |
|---|---|
| 동의 초기화 → 정상 이벤트 | "버림"(동의 전 이벤트는 어디에도 가지 않는다), 버린 이벤트 수 증가 |
| 동의함 → 정상 이벤트 | 제공사마다 Sent, `local-log 마지막 줄`에 JSON 한 줄 |
| 없는 이벤트, 타입 틀림 | 보내지 않고 스키마 오류 |
| 거절 → 앱 재시작 흉내 | 재시작 뒤에도 "거절" 유지 |
| 시나리오 "fake-b 전송 실패" | fake-b만 실패, 나머지는 Sent |

### A-6. 저장 (창: 저장)

| 할 일 | 기대 결과 |
|---|---|
| 보석 +10 저장 → 불러오기 | 저장한 값이 돌아온다. 사본·백업·클라우드 버전 표시 |
| 시나리오 "오프라인 저장 → 다시 연결" | 오프라인일 때 업로드 대기 1, 다시 연결하면 0 |
| 시나리오 "다른 기기가 더 새로 저장" | 다른 기기 저장을 받는다(덮어쓰지 않는다) |
| 시나리오 "같은 저장 버전에 다른 내용" | 충돌 질문, **충돌 때: 이 기기**를 누르면 이 기기 값으로 |
| 시나리오 "사본이 깨짐" / "사본과 백업 모두 깨짐" | 백업으로 복구 / 처음 상태로 시작하고 오류 표시 |

### A-7. 업적 (창: 업적)

| 할 일 | 기대 결과 |
|---|---|
| 업적 달성 | 토스트, 플랫폼 반영 |
| 시나리오 "오프라인 달성 → 다시 연결" | 반영 대기 1 → 다시 연결하면 0 |
| 시나리오 "줄어드는 진행도" | 진행도가 줄지 않는다 |

### A-7-1. 리소스 (창: 리소스)

| 할 일 | 기대 결과 |
|---|---|
| 시나리오 "업데이트 있음 (첫 실행)" → 카탈로그 확인 → 시작 라벨 받기 | 확인 24.0MB, 진행 표시가 끝까지, 실행 기록에 받기 완료와 Downloaded 알림. 분석 창에서 `content_downloaded` |
| 시나리오 "다운로드 중 끊김 → 이어 받기" → 시작 라벨 받기 두 번 | 첫 번째 절반쯤 Network (SIMULATED), 두 번째는 받은 부분부터 |
| 시나리오 "오프라인, 받아 둔 리소스 있음" / "오프라인, 첫 실행" → 카탈로그 확인 | 실패 Network. 받아 둔 리소스로 시작이 "가능" / "불가" |
| 시나리오 "로드 중 화면이 닫힘" → 로드 중 화면 닫기 | 1.5초 뒤 늦은 결과 반환 +1, 보유 리소스 수 그대로 |

### A-8. 로비 데모 연결

`Assets/LobbyFlow/Scenes/Boot.unity`에서 Play.

| 할 일 | 기대 결과 |
|---|---|
| 첫 실행 | 수집 동의 질문 → 로그인 → 로비 |
| 광고 보상, 보석 구매 | 지갑 증가, 업적 토스트(첫 구매, 광고 3번) |
| 챕터 입장 후 Play 종료 → 다시 Play | 고른 캐릭터·코스튬·챕터가 그대로(저장 슬롯 `lobby`) |
| 테스트 메뉴 ▸ 모의 패치를 "업데이트 있음"으로 → Boot 다시 실행 | 리소스 fake 제공사가 24.0MB 패치를 흉내 내고 패치 팝업 진행률이 끝까지. 원격 챕터에 들어가면 8.0MB 다운로드 |
| 테스트 메뉴 ▸ 모의 패치 "오프라인(캐시 있음)" → Boot 다시 실행 | "서버에 연결할 수 없어 저장된 콘텐츠로 시작합니다" |

---

## B. Steam (앱 480)

준비: Steam 클라이언트를 켜고 아무 계정으로 로그인한다. 에디터 플랫폼은 Windows.

### B-1. 자동 테스트로 한 번에

**Window ▸ General ▸ Test Runner ▸ PlayMode**, 카테고리 `Steam`(SteamProviderTests 4개)을 실행한다.

| 기대 결과 |
|---|
| 4개 통과. Console에 `Steamworks initialized (app 480, user 7656…)`, `[SteamTest] ticket check: OK`, `empty user check: … Malformed Steam ticket`, Spacewar 업적 5개, `cloud enabled True` |
| Steam 친구 목록에 "Spacewar 플레이 중"이 잠깐 보인다 |
| 테스트가 Spacewar 업적 `ACH_WIN_ONE_GAME`을 달성했다가 끝에 되돌린다. Steam ▸ 라이브러리 ▸ Spacewar ▸ 업적에서 미달성인지 본다 |

### B-2. 테스트 씬에서 Steam 제공사로

1. Project 창에서 `Assets/PlatformServices/Profiles/Windows.asset`을 복제(Ctrl+D)하고 이름을 `Steam`으로 바꾼다.
2. `Steam` 프로필 인스펙터에서 `auth`의 providerId를 `steam`, `cloudsave`를 `steam-cloud`, `achievements`를 `steam`으로 바꾼다.
3. `Assets/PlatformServices/Resources/PlatformServicesConfig.asset`의 **Editor Override**에 `Steam` 프로필을 넣는다(끝나면 비운다).
4. 테스트 씬 Play.

| 할 일 | 기대 결과 |
|---|---|
| 시작 화면 | 계정 "Ready · steam", 저장 "Ready · steam-cloud", 업적 "Ready · steam". 로그인 사용자가 `(steam:7656…)` |
| 계정 창 ▸ 로그아웃 → 로그인 | 같은 SteamID로 다시 로그인(Steam 계정에서 나갈 수는 없다) |
| 저장 창 ▸ 보석 +10 저장 → 불러오기 | 값이 돌아온다. `Steam\userdata\<계정 ID>\480\remote\`에 `ps_player-…_….sav` 파일 |
| 업적 창 ▸ 달성 | 표(`SteamAchievementsSettings`) 없이 샘플 업적 ID를 쓰면 Steam이 모르는 업적이라 `STEAM_UNKNOWN_ACHIEVEMENT`로 반영 대기에 남는다. 이것이 기대 동작이다. Create ▸ Frenil ▸ Platform Services ▸ Steam ▸ Steam Achievements Settings로 샘플 업적을 `ACH_WIN_ONE_GAME` 등에 묶어 프로필 `achievements/steam`에 연결하면 달성된다 |
| Steam 클라이언트를 끄고 Play | 계정·저장·업적 초기화 실패(`STEAM_NOT_RUNNING`). 다른 카테고리(광고, 결제, 분석)는 정상 |

### B-3. 오버레이 (Windows 빌드에서만)

1. Build Profiles ▸ Windows, **Tools ▸ App Build ▸ 플랫폼 서비스 테스트 앱 (현재 플랫폼)**(B-2의 Editor Override는 빌드에 쓰이지 않으므로, 빌드에 Steam을 쓰려면 Config의 Windows 칸에 `Steam` 프로필을 잠시 넣는다).
2. `Builds/Windows/PlatformTest/PlatformTest.exe` 실행 → Shift+Tab.

| 기대 결과 |
|---|
| Steam 오버레이가 뜬다. 광고 표시 중 오버레이를 1분 열어 두고 닫아도 시간 초과가 나지 않는다 |

---

## C. WebGL

준비: Build Profiles ▸ Web으로 플랫폼을 바꾼다(재임포트가 몇 분 걸린다. 끝나면 Windows로 되돌린다).

1. **Tools ▸ App Build ▸ 플랫폼 서비스 테스트 앱 (현재 플랫폼)**. Console에 `WebGL 빌드 완료 (…MB)`.
2. 터미널에서 서버를 띄운다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File ci/serve-webgl.ps1
```

3. 브라우저에서 `http://localhost:8765/`.

| 할 일 | 기대 결과 |
|---|---|
| 첫 화면 | 제목 "프로필 WebGL", **한글이 보인다**. 광고 fake-a > fake, 결제 web-sim, 계정 fake, 분석 local-log, 저장 local-file은 Ready, 업적은 미지원 |
| 결제 ▸ 보석 100개 | 웹 결제 카운터(페이지 1, 열림 1) → 몇 초 뒤 "지급됨 gem_100, web-order-1, 구매 확정 됨" |
| 분석 ▸ 동의함 → 정상 이벤트 | local-log Sent, 마지막 줄에 JSON |
| 저장 ▸ 보석 +10 저장 → 브라우저 새로고침 → 저장 ▸ 불러오기 | 새로고침 뒤에도 값이 남는다(IndexedDB) |
| 계정 ▸ 앱 재시작 흉내, 또는 브라우저 새로고침 | 같은 게임 사용자 ID |
| 브라우저 개발자 도구 Console | `firebase-web-config.json` 404 한 번(설정 파일이 없으니 정상), "스크립트 없음" 경고(알려진 것, SPEC 13) |

---

## D. 패키지 설치와 CI 스크립트

에디터를 열어 둔 채로 해도 된다(별도 프로젝트를 쓴다).

| 할 일 | 기대 결과 |
|---|---|
| `powershell -NoProfile -ExecutionPolicy Bypass -File ci/package-combos.ps1 -Combos ads,all` | `[ads] 통과`, `[all] 통과`, 종료 코드 0. 처음은 조합마다 몇 분 |
| `powershell -NoProfile -ExecutionPolicy Bypass -File ci/release.ps1 -Tag v0.1.0 -CheckOnly` | 지금은 "CHANGELOG [0.1.0] 이 아직 '미출시'" 8건으로 실패(정상). CHANGELOG 날짜를 넣으면 통과 |
| `powershell -NoProfile -ExecutionPolicy Bypass -File ci/release.ps1 -Tag v0.2.0 -CheckOnly` | "package.json 버전 0.1.0 (태그 0.2.0)" 실패(버전 불일치를 잡는지) |
| 빈 Unity 프로젝트를 새로 만들고 `Packages/manifest.json`에 SPEC 10.2의 두 줄(태그 대신 커밋 해시 `#<해시>`)을 넣는다 | 컴파일 오류 없음, Window ▸ Frenil ▸ Platform Services 창이 뜬다. 광고 카테고리만 보인다 |

---

## E. 휴대폰 광고

순서는 [광고 세팅 매뉴얼](../../Packages/com.frenil.platform-services.ads/Documentation~/setup.md) 7절 "실제 휴대폰 확인 순서"를 따른다. APK는 Build Profiles ▸ Android에서 **Tools ▸ App Build ▸ 플랫폼 서비스 테스트 앱 (현재 플랫폼)** → `Builds/Android/PlatformTest.apk`.

| 기대 결과 |
|---|
| AdMob "Test Ad", Yandex 데모 광고가 표시되고 보상 지급 |
| 순서 바꾸기, 1순위 실패시키기로 다른 제공사가 대신 표시 |
| 광고 중 홈으로 나갔다 1분 뒤 돌아와도 시간 초과 없음 |
| 확인한 기기와 Android 버전을 `admob.md`, `yandex.md` 상태 줄에 적는다 |

---

## F. 아직 못 하는 것

| 무엇 | 필요한 것 | 그다음 확인 |
|---|---|---|
| Firebase Android(계정, 분석) | Firebase 프로젝트, `google-services.json`, Firebase Unity SDK .tgz | [firebase.md](../../Packages/com.frenil.platform-services.auth/Documentation~/providers/firebase.md)의 동작 확인 |
| Firebase 웹 | 웹 앱 `firebaseConfig` → `Assets/StreamingAssets/firebase-web-config.json` | C를 다시 하고, 분석 창에 `firebase-web` Ready, 계정을 `firebase-web`으로 바꾸면 uid 28자 |
| GitHub Pages | 저장소 Pages 설정, `Contents: Read and write` 토큰 | `ci/pages.ps1 -Source Builds/WebGL/PlatformTest -DryRun`으로 커밋까지, 그다음 Jenkins `DEPLOY_WEBGL` |
| Jenkins 실제 실행 | Jenkins 작업 등록(jenkins-setup.md 5-1절) | 조합 컴파일 단계 통과, 태그 빌드에서 릴리스 생성, Discord 알림 |
