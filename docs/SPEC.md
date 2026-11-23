# unity-platform-services 문서 안내

이 저장소는 두 작업을 하나로 합친 것이다(2026-11-23). 각 작업의 SPEC은 따로 유지한다.

| 작업 | 다루는 것 | SPEC | 코드 |
|---|---|---|---|
| 플랫폼 서비스 | 계정, 광고, 결제 등 카테고리 패키지와 제공사(SDK) 어댑터, 3단 설정 창, 엣지케이스 테스트 씬 | [platform-services/SPEC.md](platform-services/SPEC.md) | `Packages/com.frenil.platform-services*`, `Assets/Sample` |
| Lobby Flow | Boot → 패치 → 로비 → 챕터 데모 게임, Addressables 원격 콘텐츠(CCD), 리소스 수명, Jenkins 빌드와 업로드 | [lobby-flow/SPEC.md](lobby-flow/SPEC.md) | `Packages/com.frenil.addressables-delivery`, `Assets/LobbyFlow`, `Assets/LobbyFlowContent`, `Jenkinsfile`, `ci/` |

- Lobby Flow의 기록과 가이드는 `docs/lobby-flow/records`, `docs/lobby-flow/guides`에 있다. 기록 문서는 당시 저장소 이름(`unity-lobby-flow`)과 경로를 그대로 둔다.
- 플랫폼 서비스의 SDK 연결 매뉴얼은 각 패키지의 `Documentation~`에 있다.
## 게임 흐름 연결 (2026-11-23)

```
Boot → 카탈로그 확인·패치 → 데이터 읽기 → 수집 동의(처음 한 번) → 플랫폼 서비스 초기화(자동 로그인) → 진행 불러오기 → Lobby
Lobby 상단 → 계정 표시, 보석 잔액, 광고 보고 보석 받기, 보석 100개 구매
Lobby 선택 → 캐릭터·코스튬·챕터 선택을 저장, 챕터 입장 기록, 업적(첫 구매, 광고 3번, 첫 챕터) 토스트
```

| 위치 | 하는 일 |
|---|---|
| `Assets/LobbyFlow/Runtime/Platform/GamePlatform.cs` | 서버 연결(계정 검증, 광고 보상, 결제), 플랫폼 서비스 초기화. 지난 실행의 광고 보상과 구매는 패키지가 로그인·초기화 때 다시 보내고, 여기서는 알림(`Granted`)을 초기화 전에 구독해 지갑에 더한다. 게임 서버가 없는 데모라 `com.frenil.platform-services.testing`의 가짜 서버를 서버 자리에 둔다 |
| `Assets/LobbyFlow/Runtime/UI/BootScreen.cs` | 데이터를 읽은 뒤 로그인 단계. 로그인하지 못하면 재시도·종료 팝업(정지 계정, 서버 연결 실패, 로그인 필요를 구분). 서버에 닿지 않아도 지난 세션이 있으면 오프라인으로 들어가고 로비에서 안내 |
| `Assets/LobbyFlow/Runtime/UI/LobbyPlatformBar.cs` | 로비 상단 바. 광고는 준비 안 됐으면 불러온 뒤 보여 주고, 끝까지 봤을 때만 서버에 보상을 요청한다. 구매는 서버 지급 확인 뒤에만 보석을 더한다 |
| `Assets/LobbyFlow/Runtime/Platform/GemWallet.cs` | 데모용 보석 지갑(사용자별 PlayerPrefs). 거래 ID와 광고 시청 ID마다 한 번만 더한다 |
| `Assets/LobbyFlow/Runtime/Platform/GameProgress.cs` | 진행 저장(슬롯 `lobby`, 다른 기기가 더 새로 저장했으면 받은 뒤 다시 저장)과 업적 정의·기록 |
| `Assets/LobbyFlow/Resources/LobbyAnalyticsSchema.asset` | 분석 이벤트 정의. 공통 이벤트(로그인, 광고 보상, 구매, 업적)와 `chapter_entered` |

- **오프라인 정책:** 패치의 "받아 둔 콘텐츠가 있으면 저장된 콘텐츠로 시작"과 계정의 "지난 세션으로 오프라인 이어 쓰기"가 같은 방향이다. 둘 다 안 되면 재시도·종료 팝업을 띄운다.
- **지갑이 지급 ID로 중복을 막는 이유:** 결제 패키지의 복구 알림(`IPurchaseService.Granted`)은 "구매 확정만 다시 한" 거래에도 나간다. 서버가 잔액을 갖는 실제 게임에는 문제가 없지만, 기기에 잔액을 두는 이 데모는 같은 구매를 두 번 더할 수 있어 지급 ID로 막았다(PlayMode 스모크로 확인).
- 이 연결은 원격 콘텐츠를 바꾸지 않는다. 연결 뒤에도 Windows 카탈로그 해시는 `d43873da…`로 같다.

| 확인 | 결과 |
|---|---|
| EditMode | 186개 통과 |
| PlayMode | 25개 통과(복사본). Boot → 자동 로그인 → 로비 → 광고 보상 +30 → 보석 구매 +100 → 복구를 다시 돌려도 잔액 그대로 |
| Addressables 전체 빌드 | Windows 카탈로그 해시 `d43873da…` 그대로 |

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
