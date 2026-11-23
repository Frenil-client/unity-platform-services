using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>
    /// 결제 (SPEC 6.4). 플랫폼마다 제공사(스토어)는 하나다.
    /// 흐름: 서버 주문 생성 → 스토어 결제 → 영수증 디스크 저장 → 서버 지급 확인 → 스토어 구매 확정.
    /// 게임은 PurchaseAsync가 성공했을 때만 상품을 보여 준다(서버가 지급을 확인한 뒤).
    /// </summary>
    public interface IPurchaseService : IPlatformService
    {
        IReadOnlyList<ProductInfo> Products { get; }

        /// <summary>구매가 진행 중이다. 이 동안 구매 버튼 입력만 막고 게임 시간은 흐른다.</summary>
        bool IsPurchasing { get; }

        /// <summary>
        /// 구매. 성공: 서버가 지급을 확인함. Cancelled: 결제 창을 닫음. Pending: 결제는 됐을 수 있으나 지급 확인 전("확인 중, 확인되면 지급").
        /// Backend: 품절, 영수증 검증 실패. NotReady: 진행 중이거나 너무 빠른 재입력(1초).
        /// </summary>
        Awaitable<Result<PurchaseResult>> PurchaseAsync(string productId);

        /// <summary>
        /// 미지급 복구. 디스크 대기열과 스토어의 미확정 목록을 합쳐 정상 구매와 같은 경로로 지급·확정한다.
        /// 앱 시작 때(초기화 뒤)와 유저가 재시도를 고를 때 부른다. 돌려주는 값은 이번에 지급이 확인된 수.
        /// </summary>
        Awaitable<int> RecoverAsync();

        /// <summary>결제는 됐지만 아직 끝나지 않은 구매.</summary>
        IReadOnlyList<PendingPurchase> Pending { get; }

        /// <summary>복구로 지급이 확인된 구매. 게임은 여기서 상품을 화면에 반영한다.</summary>
        event Action<PurchaseResult> Granted;
    }
}
