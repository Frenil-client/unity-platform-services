# Unity IAP (`unity-iap`)

> 상태: 설치, 컴파일, 에디터 IAP 가짜 스토어로 초기화 → 상품 조회 → 구매 → 서버 지급 → 구매 확정 흐름 검증함, AdMob·Yandex와 함께 Android APK 빌드 성공(Gradle 충돌 없음) (2026-11-23, Unity IAP 5.5.1, Unity 6000.3.9f1).
> Google Play 실결제 테스트(라이선스 테스터)는 아직 안 함.

## 지원 범위

- 플랫폼: Android(Google Play). 어댑터 asmdef의 대상은 Android와 Editor다.
- 에디터: Unity IAP의 가짜 스토어가 결제 창(IMGUI 대화상자)을 띄운다. 구매를 누르면 성공, 취소를 누르면 `Cancelled`로 끝난다. 가격은 `$0.01`, 이름은 `Fake title for <상품 ID>`로 나온다. **검증함**
- 상품 종류: 소모품(`Consumable`), 비소모품(`NonConsumable`). 구독은 아직 다루지 않는다.
- API: Unity IAP 5의 `StoreController`(`UnityIAPServices.StoreController()`). 4.x의 `IStoreListener`/`ConfigurationBuilder`는 쓰지 않는다.

## 설치

Unity 레지스트리 패키지다. 설정 창의 결제 → Unity IAP에서 **SDK 설치** 버튼을 누르거나, `Packages/manifest.json`에 직접 넣는다.

```json
"dependencies": {
  "com.unity.purchasing": "5.5.1"
}
```

- 의존성으로 `com.unity.services.core`, `com.unity.services.deployment`가 따라온다.
- 설치하면 `com.unity.purchasing` 5.0.0 이상을 감지해 `PS_SDK_UNITY_IAP` 심볼이 자동으로 켜지고, 어댑터 어셈블리(`Frenil.PlatformServices.Purchase.UnityIap`)가 컴파일된다. 심볼을 직접 넣지 않는다.
- Unity Gaming Services 프로젝트 연결과 `UnityServices.InitializeAsync()`는 필요 없다(IAP 5 기준). **검증함 (에디터)**

## 계정과 키

- Google Play Console에 앱을 만들고, **수익 창출 → 인앱 상품**에서 상품을 만든다. 상품 ID는 이 설정의 상품 ID(또는 Google Play 상품 ID)와 같아야 한다.
- 인앱 상품을 만들려면 결제 권한(`com.android.vending.BILLING`)이 들어간 APK/AAB를 한 번 업로드해야 한다. Unity IAP가 권한을 넣는다.
- Google Play 라이선스 키(공개 키)는 영수증을 기기에서 검증할 때만 쓴다. 이 패키지는 **서버가 영수증을 검증**하므로 키를 에셋에 넣지 않는다. 서버 쪽 비밀 값은 커밋하지 않는다.

## 프로젝트 설정

설정 창의 결제 → Unity IAP 설정 에셋(`UnityIapSettings`):

| 항목 | 설명 |
|---|---|
| 상품 ID | 게임 코드와 서버가 쓰는 공통 상품 ID. 예: `gem_100` |
| Google Play ID | Google Play Console의 상품 ID. 비우면 상품 ID를 쓴다 |
| 종류 | Consumable 또는 NonConsumable |
| 제한 시간 | 스토어 연결, 상품 조회, 구매 확정을 기다리는 최대 시간(초). 기본 15 |

- 테스트라면 'SDK 설정' 영역의 **샘플 상품 채우기**로 `gem_100`, `starter_pack`, `remove_ads`를 넣는다(가짜 스토어와 같은 상품).
- 상품 이름과 가격은 에셋에 적지 않는다. 스토어가 돌려준 현지화 값을 쓴다.
- **IAP 프로젝트 설정 열기**는 Project Settings → Services → In-App Purchasing을 연다.

## 활성화

1. 설정 창에서 플랫폼(Android)을 고른다.
2. 결제 카테고리에서 Unity IAP를 적용한다. 결제는 한 플랫폼에 제공사 하나만 쓴다.
3. 게임 코드는 서비스 초기화 전에 서버를 연결한다.

```csharp
PlatformPurchase.Configure(myBackend);   // IPurchaseBackend: 서버 주문, 영수증 검증과 지급
await PlatformServices.InitializeAsync();
await PlatformPurchase.Service.RecoverAsync(); // 지난 실행에서 끝나지 않은 구매
```

## 동작 확인

| 확인 | 방법 | 기대 결과 |
|---|---|---|
| 초기화 | 에디터에서 프로필을 Unity IAP로 두고 Play | 초기화 완료, 상품 목록에 가짜 스토어 이름과 `$0.01` |
| 구매 | 테스트 씬 결제 창에서 상품 구매 → IAP 가짜 스토어 창에서 Buy | 서버 지급 → 구매 확정 됨 |
| 취소 | 가짜 스토어 창에서 Cancel | 구매 취소(안내 없음), 서버 지급 요청 없음 |
| 실기기 | 내부 테스트 트랙 + 라이선스 테스터 계정으로 설치 | Google Play 결제 창, 테스트 카드로 결제, 지급 뒤 구매 확정 |

테스트 씬의 엣지케이스 시나리오(응답 유실, 앱 종료 등)는 가짜 스토어(`fake`) 전용이다. Unity IAP를 적용한 상태에서 시나리오를 누르면 적용할 수 없다는 안내만 나온다.

## 구매 흐름에서 어댑터가 하는 일

| 서비스 호출 | Unity IAP 호출 | 결과 |
|---|---|---|
| `InitializeAsync` | `Connect()` → `FetchProducts(...)` | `OnProductsFetched`로 상품 목록. 전부 실패하면 `Sdk` 오류 |
| `PurchaseAsync` | `PurchaseProduct(product)` | `OnPurchasePending` → 영수증. `OnPurchaseFailed`의 `UserCancelled` → `Cancelled`, `ExistingPurchasePending` → `Pending`, 연결 문제 → `Network`, 나머지 → `Sdk` |
| (보호자 승인 대기) | `OnPurchaseDeferred` | `Pending`. 승인되면 다음 복구가 지급한다 |
| `GetUnconfirmedAsync` | `FetchPurchases()` | `Orders.PendingOrders` = 결제됐지만 구매 확정 안 된 거래 |
| `ConfirmAsync` | `ConfirmPurchase(pendingOrder)` | `OnPurchaseConfirmed`(ConfirmedOrder 또는 FailedOrder) |

- 구매 확정은 **서버가 지급을 확인한 뒤에만** 한다. 확정하지 않은 Google Play 거래는 3일 뒤 자동 환불되므로, 지급 확인을 못 받은 거래는 디스크 대기열에 남겨 다음 실행의 복구가 처리한다.
- `ProcessPendingOrdersOnPurchasesFetched(false)`로 두어, 지난 실행의 거래가 구매 이벤트로 섞여 들어오지 않게 한다. 복구는 `FetchPurchases`로만 한다.
- 서버에 넘기는 영수증은 `order.Info.Receipt`(Unity 통합 영수증 JSON)다. 서버는 그 안의 `Payload`로 Google Play Developer API 검증을 한다.

## 문제 해결

| 증상 | 원인과 해결 |
|---|---|
| 설정 창에 Unity IAP가 "SDK 없음" | `com.unity.purchasing` 5.0.0 미만이거나 미설치. 5.x로 설치 |
| 초기화가 `NotSupported: UnityIapSettings is not linked` | 프로필의 Unity IAP 항목에 설정 에셋이 없다. 설정 창에서 적용을 다시 누른다 |
| 초기화가 `NO_PRODUCTS` | 스토어가 상품을 하나도 돌려주지 않았다. Google Play Console 상품 ID와 상태(활성)를 확인한다 |
| 초기화가 `TIMEOUT` | 스토어 연결이 늦다. 기기의 Google Play 로그인 상태, 제한 시간을 확인한다 |
| 구매 확정이 `NO_PENDING_ORDER` | 이번 실행에서 받은 거래가 아니다. 다음 `RecoverAsync`가 `FetchPurchases`로 다시 받아 확정한다 |

## 제거

1. 설정 창에서 결제 제공사를 다른 것으로 바꾼다.
2. `com.unity.purchasing`을 제거한다. 심볼이 꺼지고 어댑터 어셈블리가 빠진다.
3. `Assets/PlatformServices/Settings/purchase/unity-iap.asset`은 남겨 둬도 되고 지워도 된다.
