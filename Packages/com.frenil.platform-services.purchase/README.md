# Frenil Platform Services - Purchase

결제 카테고리. 플랫폼마다 스토어(제공사)가 하나다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 1단계(순수 로직, 결제 흐름, fake 스토어, 가짜 서버, EditMode 테스트) 완료. 2단계(샘플 테스트 씬의 결제 테스트 창과 엣지케이스 시나리오) 완료. 3단계 Unity IAP 어댑터(에디터 흐름 검증) 완료. 웹 결제 흉내 `web-sim` 완료(에디터 흐름 검증, WebGL 빌드는 M2). Steam 결제 흉내는 만들지 않는다.
> 실결제 없음.

## 제공사

| ID | 스토어 | 플랫폼 | 상태 |
|---|---|---|---|
| `fake` | 가짜 스토어 | 전체 | 결제 취소·실패, 결제 직후 앱 종료, 구매 확정 실패를 재현한다 |
| `unity-iap` | Unity IAP 5 (Google Play) | Android, 에디터 | 에디터 IAP 가짜 스토어로 전체 흐름 검증. 설치와 설정은 [매뉴얼](Documentation~/providers/unity-iap.md) |
| `web-sim` | 웹 결제 흉내 (폴링) | WebGL, 에디터 | 결과를 돌려주지 않는 결제 페이지, 주문 상태 폴링, 탭 복귀 조회, 최대 대기 초과 뒤 복구. [매뉴얼](Documentation~/providers/web-sim.md) |

## 흐름

```
PurchaseAsync(productId)
 1. IPurchaseBackend.CreateOrderAsync   서버 주문. 한정 상품은 여기서 수량 확보 (품절이면 결제 시작 안 함)
 2. PurchaseProviderBase.PurchaseAsync  스토어 결제 → 영수증
 3. PurchaseGrantQueue.Add + Save       지급 요청 전에 디스크에 먼저 저장
 4. IPurchaseBackend.GrantAsync         서버 영수증 검증과 지급 (거래 ID로 한 번만)
 5. PurchaseProviderBase.ConfirmAsync   스토어 구매 확정 → 대기열 삭제
```

- 지급 응답이 없으면 같은 거래 ID로 3회 자동 재시도, 그래도 안 되면 `Pending`("확인 중, 확인되면 지급")과 대기열 유지.
- 서버가 거절하면(`Backend`: 품절, 영수증 검증 실패) 지급도 구매 확정도 하지 않는다.
- 지급은 됐는데 구매 확정이 실패하면 성공으로 돌려주고, 다음 복구 때 구매 확정만 다시 한다(재지급 없음).
- **복구**(`RecoverAsync`)는 디스크 대기열과 스토어의 미확정 목록을 합쳐 4~5단계를 그대로 다시 탄다. 별도 분기가 없다.
- **복구 알림(`Granted`)은 구매 확정만 다시 한 거래에도 나간다.** 지급은 이미 끝났고 구매 확정만 실패했던 거래가 복구에서 확정되면 다시 알린다. 서버가 잔액을 갖는 게임은 서버 잔액을 다시 읽으면 되고, 클라이언트에서 재화를 더하는 경우는 `TransactionId`로 한 번만 더한다.
- 결제 중에는 구매 버튼 입력만 막고(`IsPurchasing`), 1초 안의 재입력도 막는다.

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Purchase.Core`, `Frenil.PlatformServices.Purchase`를 참조한다.

```csharp
// 시작 때 한 번 (서비스 초기화 전)
// 계정 패키지를 쓰면 로그인이 사용자 ID를 채운다. 계정 패키지가 없을 때만 게임이 직접 넣는다.
PlatformServices.Player.SetPlayerId(userId);
PlatformPurchase.Configure(myPurchaseBackend);          // IPurchaseBackend 구현
var purchase = PlatformPurchase.Service;
purchase.Granted += r => GiveProduct(r.ProductId);      // 복구로 확인된 구매. 초기화 전에 건다
await PlatformServices.InitializeAsync();                // 끝나면 지난 실행의 구매를 스스로 복구한다(로그인 사용자가 바뀔 때도)

// 구매 버튼
var result = await purchase.PurchaseAsync("gem_100");
if (result.IsSuccess) GiveProduct(result.Value.ProductId);
else if (result.Error.Kind == ErrorKind.Pending) ShowToast("결제 확인 중입니다. 확인되면 지급됩니다.");
else if (result.Error.Kind == ErrorKind.Cancelled) { /* 안내 없음 */ }
```

## 서버가 지켜야 할 것 (`IPurchaseBackend`)

- `CreateOrderAsync`: 한정 상품은 주문을 만드는 시점에 남은 수량을 검사한다. 품절은 `Backend`(`SOLD_OUT`).
- `GrantAsync`: 영수증을 검증하고, **같은 거래 ID는 한 번만 지급**한다. 다시 오면 "이미 지급됨"(`alreadyGranted: true`)으로 성공을 돌려준다.
- 거절은 `Backend`, 통신 문제는 `Network`로 구분한다.

개발과 테스트에는 `com.frenil.platform-services.testing`의 `FakePurchaseBackend`를 쓴다.
