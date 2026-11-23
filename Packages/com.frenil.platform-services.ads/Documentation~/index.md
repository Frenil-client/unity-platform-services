# 광고 카테고리

세팅 순서는 [setup.md](setup.md). 이 문서는 제공사 비교, 여러 제공사 규칙, 엣지케이스 값을 정리한다.

## 제공사 비교

| 제공사 | 플랫폼 | 필요한 계정 | 무료 테스트 | 함께 쓰기 |
|---|---|---|---|---|
| AdMob | Android | 없음 (Google 공개 테스트 ID) | 가능 (에디터 대체 광고, BlueStacks 검증함) | Yandex와 APK 빌드, 양방향 우선순위 대체 검증함 (BlueStacks) |
| Yandex Mobile Ads | Android | 없음 (데모 광고 단위, BlueStacks 검증함) | 기기·에뮬레이터만 (에디터 미지원) | AdMob과 APK 빌드, 양방향 우선순위 대체 검증함 (BlueStacks) |

## 여러 제공사 규칙

- 초기화: 등록된 제공사를 병렬로 초기화한다. 하나가 실패해도 나머지로 계속한다. 모두 실패하면 서비스 초기화가 실패한다.
- 불러오기: 위치마다 준비되지 않은 제공사가 불러온다. 표시했거나 표시에 실패한 제공사는 바로 다시 불러온다.
- 표시: 우선순위 순서로 준비된 첫 제공사. 실패하면 같은 요청 안에서 다음 준비된 제공사. 모두 실패하면 `Sdk` 오류(시도한 제공사 목록과 마지막 원문 코드).
- 중간에 닫음: 성공 결과(`Outcome == Closed`). 다음 제공사로 넘기지 않는다.

## 엣지케이스

| 상황 | 처리 |
|---|---|
| 불러오기 콜백이 안 옴 | 30초(`AdsModule.LoadTimeoutSeconds`) 뒤 `Network` 오류, 다른 제공사는 계속 |
| 표시 중 표시 호출 | `NotReady`로 거절 |
| 불러온 광고 만료 | 표시 요청 때 다시 불러 둔다 |
| 보상 콜백이 닫힘보다 늦음 | 닫힌 뒤 0.5초(`RewardedShowTracker.RewardGraceSeconds`) 안이면 `Completed`. 더 늦으면 `Closed` (알려진 한계) |
| 닫힘 콜백이 안 옴 | 300초(`RewardedShowTracker.CloseTimeoutSeconds`) 뒤 보상을 받았으면 `Completed`, 아니면 `CLOSE_TIMEOUT` |
| 보상 지급 응답 없음 | 같은 시청 ID로 3회 자동 재시도, 다 쓰면 `Pending`. 대기열은 디스크에 남아 다음 로그인 때 스스로 다시 보낸다(`ProcessPendingAsync`로 바로 보낼 수도 있다) |
| 서버 거절 | `Backend` 오류, 재시도 안 함 |

새 제공사는 SDK 콜백을 `RewardedShowTracker`의 `OnRewarded`, `OnClosed`, `OnFailed`로 넘기면 위 규칙을 그대로 따른다.

## 주의

- AdMob 같은 광고 SDK는 대부분 자체 미디에이션 플랫폼이다. 이 패키지는 클라이언트에서 SDK를 고를 뿐 SDK 내부 미디에이션을 대신하지 않는다. 실무에서는 미디에이션 SDK 하나가 기본이고, 여러 개 등록은 SDK 교체 기간의 대체나 비교 용도다.
- 한 미디에이션 SDK의 네트워크 어댑터와 다른 SDK를 함께 설치하면 Android 라이브러리 중복이나 버전 충돌이 날 수 있다. 겪은 조합은 각 제공사 매뉴얼의 "함께 쓸 때"에 적는다.
