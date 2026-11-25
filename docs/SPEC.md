# unity-platform-services 문서 안내

이 저장소는 두 작업을 하나로 합친 것이다(2026-11-23). 각 작업의 SPEC은 따로 유지한다.

| 작업 | 다루는 것 | SPEC | 코드 |
|---|---|---|---|
| 플랫폼 서비스 | 계정, 광고, 결제, 리소스(Addressables) 등 카테고리 패키지와 제공사(SDK) 어댑터, 3단 설정 창, 엣지케이스 테스트 씬 | [platform-services/SPEC.md](platform-services/SPEC.md) | `Packages/com.frenil.platform-services*` (테스트 씬은 testing 패키지 샘플) |
| Lobby Flow | Boot → 패치 → 로비 → 챕터 데모 게임, Addressables 원격 콘텐츠(CCD) 빌드와 배포, Jenkins 빌드와 업로드. 실행 중 패치와 리소스 로드는 플랫폼 서비스 리소스 카테고리를 쓴다 | [lobby-flow/SPEC.md](lobby-flow/SPEC.md) | `Packages/com.frenil.addressables-delivery`, `Assets/LobbyFlow`, `Assets/LobbyFlowContent`, `Jenkinsfile`, `ci/` |

- Lobby Flow의 기록과 가이드는 `docs/lobby-flow/records`, `docs/lobby-flow/guides`에 있다. 기록 문서는 당시 저장소 이름(`unity-lobby-flow`)과 경로를 그대로 둔다.
- 플랫폼 서비스의 SDK 연결 매뉴얼은 각 패키지의 `Documentation~`에 있다.
## 게임 흐름: 로비에서 플랫폼 서비스 체험 (2026-11-24)

플랫폼 서비스의 테스트 씬(`PlatformServicesTest`)은 엣지케이스를 골라 재현하는 도구로 둔다. 로비 게임은 플레이어가 실제 게임처럼 계정, 광고, 결제, 분석, 저장, 업적을 겪는 곳이다.

```
Boot → 카탈로그 확인·패치 → 데이터 읽기 → 수집 동의(처음 한 번) → 플랫폼 서비스 초기화
     → 로그인 화면(게스트 / 데모 계정 A / 데모 계정 B). 지난번 로그인이 기억돼 있으면 자동 로그인으로 건너뜀
     → 진행 불러오기 → Lobby
Lobby 상단 바 → 계정(창) · 보석 · 광고 보상(하루 5번) · 상점 · 업적 · 설정
Lobby 본문   → 캐릭터 상세(살펴본 캐릭터 기록) · 코스튬 · 챕터 선택(저장) → 챕터 입장 → 던전의 클리어 버튼(보상)
```

| 화면 | 겪는 것 |
|---|---|
| 로그인 화면 `TitlePopup` | 게스트(창 없는 익명 로그인) 또는 데모 계정(로그인 창 흉내). 정지 계정과 서버 연결 실패 안내 |
| 계정 창 `AccountPopup` | 게스트 진행을 데모 계정에 연결(사용자 ID 그대로), 다른 계정으로 전환(그 계정의 보석·진행·업적), 로그아웃(로그인 화면으로) |
| 광고 버튼 | 우선순위 대체로 광고 표시, 끝까지 봐야 보상. 서버가 하루 5번까지 지급(`DAILY_LIMIT`). 광고 제거를 샀으면 광고 없이 바로 보상 |
| 상점 `ShopPopup` | 보석 100개(소모품), 스타터 팩(계정당 1회, `SOLD_OUT`), 광고 제거(비소모품, `ALREADY_OWNED`), 구매 복원. "확인 중"이면 다음 접속 때 자동 지급 |
| 업적 `AchievementsPopup` | 7개(첫 구매, 광고 3번, 첫 챕터, 챕터 3곳, 캐릭터 3명, 코스튬, 첫 클리어)의 진행도와 플랫폼 반영 대기 |
| 설정 `SettingsPopup` | 수집 동의 바꾸기, 저장 상태와 지금 동기화. 개발 빌드에서는 개발자 메뉴: 서버 끊기, 다음 지급 응답 없음(확인 중 만들기), 다른 기기 저장 흉내, 같은 버전 저장 충돌(질문 팝업), 최근 분석 기록 |
| 던전 `DungeonClearBar` | 클리어를 누르면 서버 보상 +20, `stage_cleared` 기록, 첫 클리어 업적. 앱에 내장된 Resources 프리팹이라 원격 챕터 번들을 바꾸지 않는다 |

| 위치 | 하는 일 |
|---|---|
| `Assets/LobbyFlow/Runtime/Platform/DemoServer.cs` | 게임 서버 흉내. 계정 검증과 계정 연결, 광고 보상(시청 ID당 한 번, 하루 5번), 결제 주문과 지급(거래 ID당 한 번, 상품 규칙), 던전 클리어 보상. 잔액과 보유 상품을 갖고, 기록을 `persistentDataPath/lobbyflow/demo-server.json`에 남긴다 |
| `Assets/LobbyFlow/Runtime/Platform/GamePlatform.cs` | 조립 지점. 데모 서버 연결, 플랫폼 서비스 초기화, 로그인·연결·전환·로그아웃, 수집 동의, 광고 없이 보상, 클리어. 복구 알림과 분석 기록(`Tracked`)을 초기화 전에 구독 |
| `Assets/LobbyFlow/Runtime/Platform/GemWallet.cs` | 보석 표시. 잔액은 서버가 갖고 클라이언트는 서버 값을 보여 주기만 한다 |
| `Assets/LobbyFlow/Runtime/Platform/GameProgress.cs` | 진행 저장(선택, 살펴본 캐릭터, 들어간 챕터)과 업적 정의·기록, 저장 충돌 질문, 다른 기기 저장 흉내 |
| `Assets/LobbyFlow/Resources/LobbyAnalyticsSchema.asset` | 분석 이벤트 정의. 공통 이벤트(로그인, 광고 보상, 구매, 업적), `chapter_entered`, `stage_cleared` |

- **잔액을 서버에 둔 이유(바뀐 점):** 이전에는 서버가 실행마다 새로 만들어지는 가짜 서버라 잔액을 기기에 두고 지급 ID로 중복을 막았다. 지금은 데모 서버가 기록을 파일에 남기므로 실제 게임처럼 서버가 잔액을 갖는다. 같은 지급이 복구로 다시 알려져도 서버가 한 번만 더했으므로 클라이언트는 다시 읽기만 한다.
- **로그인 기억:** 실제 SDK는 기기에 로그인을 기억한다. 가짜 SDK는 메모리에만 두므로 로비가 PlayerPrefs에 대신 기억하고, 기억이 있을 때만 자동 로그인한다(`PlatformAuth.Configure(…, autoSignIn)`).
- **오프라인 정책:** 패치의 "받아 둔 콘텐츠가 있으면 저장된 콘텐츠로 시작"과 계정의 "지난 세션으로 오프라인 이어 쓰기"가 같은 방향이다.
- 원격 콘텐츠(Addressables)는 바꾸지 않는다. 바뀐 것은 Boot·로비 씬과 내장 UI 프리팹뿐이다.

| 확인 | 결과 |
|---|---|
| EditMode | 296개 통과(데모 서버 7개 추가) |
| PlayMode | 29개 통과(복사본). 로비 여정 스모크: 처음 실행 → 수집 동의 → 게스트 → 광고 +30 → 보석·스타터 팩·광고 제거 구매 → 광고 없이 보상 → 지급 응답 없음으로 확인 중 → 데모 계정 A 연결(사용자 ID 그대로, 확인 중이던 보상 자동 지급) → B 전환(새 진행) → A 복귀 → 업적 7개 → 동의 철회 뒤 기록 버림 → 다른 기기 저장 불러옴 → 챕터 1 클리어 보상과 업적 → 로그아웃 → 로그인 화면 → A로 다시 로그인 |

## 병합 뒤 확인 (2026-11-23)

플랫폼 서비스 패키지와 광고·결제 SDK(AdMob, Yandex, Unity IAP)를 더한 뒤에도 Lobby Flow의 결과가 그대로인지 확인했다.

| 확인 | 결과 |
|---|---|
| Addressables 전체 빌드(CCD 프로필) 카탈로그 해시 | Windows `d43873da…`, Android `f871d691…`. 병합 전 마지막 CCD v1 릴리스(`lobby-flow/records/2026-11-05-ccd-v1-v2.md` 마지막 절)와 같다 |
| 원격 번들 이름(Windows) | 병합 전 lobby-flow의 `ServerData`와 7개 모두 같다 |
| 콘텐츠 업데이트 기준 파일 | 새로 만든 `addressables_content_state.bin`이 커밋된 Windows, Android 파일과 바이트 단위로 같다 |
| Android 개발 빌드 | Addressables, AdMob, Yandex, Unity IAP를 함께 넣고 APK 빌드 성공(Gradle 충돌 없음). BlueStacks에서 실행 확인 |
| 테스트 | EditMode 186개, PlayMode 18개(Jenkins #28, 새 저장소 `main`) |
| UI 배율 | 테스트 씬 창은 이제 로비의 UIBootstrap(기준 1920×1080)으로 열린다. 이전 설정(1080×1920)과 둘 다 `matchWidthOrHeight` 0.5라 배율이 √(너비×높이 / (1920×1080))으로 같다 |

## 리소스 카테고리로 합침 (2026-11-25)

로비의 Addressables 실행 코드(시작 패치, 챕터 다운로드, 화면 단위 리소스 소유, 보유 수)가 플랫폼 서비스와 따로 놀던 것을 리소스 카테고리(`com.frenil.platform-services.content`)로 옮겼다. 이제 로비의 계정, 광고, 결제, 분석, 저장, 업적, 리소스가 같은 프로필, 같은 설정 창, 같은 테스트 씬, 같은 공통 이벤트 통로를 쓴다.

| 전 | 후 |
|---|---|
| `LobbyServices.PatchService`가 테스트 메뉴 값으로 `AddressablesPatchService` / `SimulatedPatchService`를 골랐다 | 프로필의 `content` 제공사(`fake`는 기본 실제 Addressables 통과, Android는 `addressables`). 테스트 메뉴의 모의 패치 버튼은 `FakeContent` 시나리오를 바꾼다 |
| 패치 실패는 `PatchNetworkException` 예외 | 다른 카테고리처럼 `Result`(Network, 흉내면 `SIMULATED`) |
| `AssetHandleSet`, `ResourceCounters`(Delivery 패키지) | `ContentHandleSet`, `ContentCounters`. 미리보기 로더(`ContentPreviewAssetLoader`)와 데이터 로더도 서비스로 로드한다 |
| 다운로드 완료는 로그만 | 공통 이벤트 `content_downloaded`. 로비 분석 스키마가 공통 이벤트를 포함하므로 따로 코드 없이 기록된다(Boot 패치는 수집 동의를 묻기 전이라 첫 실행에는 기록하지 않는다) |
| CCD 배지는 패치 서비스 안에서 적용 | `IContentCatalogGuard`(로비의 `CcdBadgeGuard`)가 카탈로그 확인 앞뒤에 적용하고 되돌린다 |
| 테스트 씬에 리소스 없음 | 리소스 창과 시나리오 9개(최신, 업데이트, 오프라인 두 가지, 끊김 뒤 이어 받기, 챕터 라벨, 로드 실패, 늦은 결과, 실제 통과) |

- Addressables 콘텐츠와 빌드는 바꾸지 않았다. CCD 주소 클래스 이름(`LobbyFlow.Patching.CcdConfig`)도 그대로라 카탈로그 내용은 같다.
- 확인: EditMode 307개 통과(리소스 11개, 용량 표시 테스트 이전), 로비 PlayMode 9개 통과(모의 패치 테스트는 리소스 패키지 테스트로 옮김), Boot 임시 PlayMode로 `fake` 통과 모드에서 카탈로그 확인과 데이터 4개 로드(보유 수 0으로 돌아옴) 확인. 빈 프로젝트에서 테스트 씬 리소스 창, 확인, 받기, 로드 확인.