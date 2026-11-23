namespace Frenil.PlatformServices.Purchase
{
    public static class PurchaseCategory
    {
        public static readonly string Id = "purchase";
    }

    public enum ProductType
    {
        /// <summary>여러 번 살 수 있다(재화). 지급 뒤 스토어에서 소비 처리한다.</summary>
        Consumable = 0,

        /// <summary>한 번만 산다(광고 제거 등).</summary>
        NonConsumable,
    }

    public sealed class ProductInfo
    {
        public ProductInfo(string id, string title, string priceText, ProductType type)
        {
            Id = id;
            Title = title;
            PriceText = priceText;
            Type = type;
        }

        public string Id { get; }

        public string Title { get; }

        /// <summary>스토어가 준 현지화된 가격 문자열.</summary>
        public string PriceText { get; }

        public ProductType Type { get; }
    }

    /// <summary>스토어가 돌려준 결제 결과. 아직 지급 전이다.</summary>
    public readonly struct StorePurchase
    {
        public StorePurchase(string transactionId, string productId, string receipt)
        {
            TransactionId = transactionId;
            ProductId = productId;
            Receipt = receipt;
        }

        public string TransactionId { get; }

        public string ProductId { get; }

        public string Receipt { get; }
    }

    /// <summary>게임 코드가 받는 구매 결과. 서버가 지급을 확인한 뒤에만 만들어진다.</summary>
    public sealed class PurchaseResult
    {
        public PurchaseResult(string productId, string transactionId, string providerId, bool alreadyGranted, bool confirmed,
            bool recovered)
        {
            ProductId = productId;
            TransactionId = transactionId;
            ProviderId = providerId;
            AlreadyGranted = alreadyGranted;
            Confirmed = confirmed;
            Recovered = recovered;
        }

        public string ProductId { get; }

        public string TransactionId { get; }

        public string ProviderId { get; }

        /// <summary>이전 요청에서 이미 지급됐다(응답만 유실). 게임은 성공으로 처리한다.</summary>
        public bool AlreadyGranted { get; }

        /// <summary>스토어 구매 확정까지 끝났다. false면 다음 복구 때 구매 확정만 다시 한다(재지급 없음).</summary>
        public bool Confirmed { get; }

        /// <summary>복구(RecoverAsync)로 지급된 구매.</summary>
        public bool Recovered { get; }
    }
}
