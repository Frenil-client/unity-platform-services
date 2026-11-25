# 결제 (purchase)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.purchase` · 서비스 `IPurchaseService` · 제공사 fake, unity-iap, web-sim

스토어 결제와 서버 지급 사이에 앱이 꺼져도 잃지 않게 합니다. 결제가 끝나면 영수증을 **디스크에 먼저 저장**하고, 게임 서버가 지급을 확인한 뒤에만 스토어 구매를 확정합니다. 확정 전 구매는 다음 실행 때 스스로 복구합니다. 제공사는 하나만 씁니다.

## 연결

```csharp
PlatformPurchase.Configure(myServer);   // IPurchaseBackend: 주문, 영수증 확인, 거래 ID로 한 번만 지급
PlatformPurchase.Service.Granted += r => Toast($"늦었던 구매 {r.ProductId} 지급");   // 복구로 지급된 것
```

## 구매 흐름

![결제 사용](diagrams/purchase.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「결제 사용」 페이지

구매 확정이 실패해도 게임에는 성공으로 돌려주고, 대기열에 남겨 다음 복구 때 확정만 다시 합니다(재지급 없음).

### 웹 결제 (web-sim)

WebGL에서는 결제 페이지가 새 탭에서 열리고 **앱이 결과를 받지 못합니다.** 서버에 주문 상태를 폴링합니다.

![웹 결제 대기](diagrams/web-purchase.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「웹 결제 대기」 페이지

## 사용

```csharp
var purchase = PlatformPurchase.Service;
foreach (var p in purchase.Products) AddRow(p.Id, p.Title, p.PriceText);   // 이름과 가격은 스토어 값

var result = await purchase.PurchaseAsync("gem_100");
if (result.IsSuccess) Toast("구매 완료");
else if (result.Error.Kind == ErrorKind.Pending) Toast("결제 확인 중. 확인되면 지급됩니다.");
else if (result.Error.Kind != ErrorKind.Cancelled) ShowError(result.Error);

var recovered = await purchase.RecoverAsync();   // 구매 복원 버튼. 초기화 때는 스스로 함
```

- 스토어에 연결하지 못하면 서비스 `State`가 `Ready`가 아닙니다. 상점 창은 버튼을 끄고 이유를 알립니다.
- 확정 전 구매는 `Pending` 목록(`Granted == false`)으로 볼 수 있습니다.

제공사별 SDK 연결: [`Documentation~/providers`](../../../Packages/com.frenil.platform-services.purchase/Documentation~/providers) · 테스트 씬 시나리오 18개: [테스트 씬](../test-scene.md#카테고리별-창)
