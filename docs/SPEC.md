# unity-platform-services 문서 안내

이 저장소는 두 작업을 하나로 합친 것이다(2026-11-23). 각 작업의 SPEC은 따로 유지한다.

| 작업 | 다루는 것 | SPEC | 코드 |
|---|---|---|---|
| 플랫폼 서비스 | 계정, 광고, 결제 등 카테고리 패키지와 제공사(SDK) 어댑터, 3단 설정 창, 엣지케이스 테스트 씬 | [platform-services/SPEC.md](platform-services/SPEC.md) | `Packages/com.frenil.platform-services*`, `Assets/Sample` |
| Lobby Flow | Boot → 패치 → 로비 → 챕터 데모 게임, Addressables 원격 콘텐츠(CCD), 리소스 수명, Jenkins 빌드와 업로드 | [lobby-flow/SPEC.md](lobby-flow/SPEC.md) | `Packages/com.frenil.addressables-delivery`, `Assets/LobbyFlow`, `Assets/LobbyFlowContent`, `Jenkinsfile`, `ci/` |

- Lobby Flow의 기록과 가이드는 `docs/lobby-flow/records`, `docs/lobby-flow/guides`에 있다. 기록 문서는 당시 저장소 이름(`unity-lobby-flow`)과 경로를 그대로 둔다.
- 플랫폼 서비스의 SDK 연결 매뉴얼은 각 패키지의 `Documentation~`에 있다.
- 두 작업을 한 게임 흐름(Boot → 패치 → 로그인 → 로비 → 상점과 광고 보상)으로 잇는 작업은 다음 단계다.
