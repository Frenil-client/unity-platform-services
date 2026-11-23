using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase
{
    /// <summary>
    /// 결제 제공사(스토어) 어댑터의 기반. 새 제공사는 이것을 상속하고 ProviderRegistry에 등록한다.
    /// 스토어 콜백은 메인 스레드로 넘긴 뒤 결과를 돌려준다.
    /// </summary>
    public abstract class PurchaseProviderBase : IProvider
    {
        protected PurchaseProviderBase(ProviderContext context)
        {
            Context = context;
        }

        public string ProviderId => Context.ProviderId;

        protected ProviderContext Context { get; }

        public abstract Awaitable<Result> InitializeAsync();

        /// <summary>초기화 뒤 스토어에서 받은 상품 목록.</summary>
        public abstract IReadOnlyList<ProductInfo> Products { get; }

        /// <summary>
        /// 스토어 결제. 성공하면 영수증을 돌려준다(아직 지급 전, 구매 확정 전).
        /// 사용자가 창을 닫으면 ErrorKind.Cancelled.
        /// </summary>
        public abstract Awaitable<Result<StorePurchase>> PurchaseAsync(string productId, string orderId);

        /// <summary>결제는 됐지만 구매 확정되지 않은 스토어 거래 목록. 복구 때 대기열과 합친다.</summary>
        public abstract Awaitable<Result<IReadOnlyList<StorePurchase>>> GetUnconfirmedAsync();

        /// <summary>서버가 지급을 확인한 뒤 부른다. 소모품은 소비 처리, 비소모품은 승인 처리.</summary>
        public abstract Awaitable<Result> ConfirmAsync(string transactionId);
    }
}
