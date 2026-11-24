# Changelog

## [0.1.0] - 미출시

### 추가
- `IPurchaseService`: 상품 목록, 구매, 미지급 복구, 대기 구매, 복구 지급 이벤트, 진행 중 표시
- 결제 흐름 `PurchaseService`: 서버 주문 → 스토어 결제 → 디스크 저장 → 서버 지급(재시도, Pending) → 스토어 구매 확정. 복구도 같은 경로
- `IPurchaseBackend`(주문, 지급), `PurchaseProviderBase`(결제, 미확정 목록, 구매 확정), `PlatformPurchase.Configure`
- 순수 로직(`Purchase.Core`): `PurchaseGrantQueue`(거래 ID 중복 방지, 지급 확인과 구매 확정 분리, 영수증 Base64 저장), `PollingSchedule`(웹 결제 폴링 2초 → 1.5배 → 최대 10초, 최대 120초, 탭 복귀 시 즉시)
- 가짜 스토어 `fake`(`FakePurchaseProvider`, `FakeStore`): 결제 취소·실패, 결제 직후 앱 종료, 구매 확정 실패
- 구매 버튼 재입력 제한 1초, 결제 중 입력 차단
- 설정 창 결제 제공사 목록(`PurchaseProviderCatalog`)에 테스트용 `fake`
- Unity IAP 5 어댑터 `unity-iap`(`UnityIapPurchaseProvider`, `UnityIapSettings`): `com.unity.purchasing` 5.0.0 이상이면 `PS_SDK_UNITY_IAP`로 자동 컴파일. 설정 창 SDK 설치 버튼, 샘플 상품 채우기, 상품 목록 점검, 연결 매뉴얼
- 서버가 지급을 확인하면 공통 이벤트 `purchase_completed`를 내보낸다(구매 확정만 다시 한 복구는 내보내지 않음)
- 초기화가 끝날 때와 사용자가 바뀔 때 미지급 복구를 스스로 시작한다. `RecoverAsync`는 이미 돌고 있으면 그것을 기다려 결과를 돌려준다. 복구 알림(`Granted`)은 `PlatformServices.InitializeAsync` 전에 구독한다
- 웹 결제 흉내 `web-sim`(`WebSimPurchaseProvider`, `WebPaymentSim`): 결제 페이지는 결과를 돌려주지 않고 주문 상태 폴링(`PollingSchedule`)과 탭 복귀 조회로 확인한다. 최대 대기를 넘기면 `Pending`(`WEB_TIMEOUT`), 늦은 결제는 복구가 지급한다. 매뉴얼 `Documentation~/providers/web-sim.md`
- 제공사 어셈블리에 `[assembly: AlwaysLinkAssembly]`: 게임 코드가 참조하지 않고 프로필로만 고르는 제공사가 IL2CPP 코드 제거로 빌드에서 빠지던 문제(WebGL 빌드에서 `local-file`이 미지원으로 나옴)

### 게임팀이 할 일
- 없음 (첫 버전)
