using System.IO;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase
{
    public sealed class PurchaseOrder
    {
        public PurchaseOrder(string orderId, string productId)
        {
            OrderId = orderId;
            ProductId = productId;
        }

        public string OrderId { get; }

        public string ProductId { get; }
    }

    public sealed class PurchaseGrantRequest
    {
        public PurchaseGrantRequest(string transactionId, string productId, string providerId, string playerId, string orderId,
            string receipt)
        {
            TransactionId = transactionId;
            ProductId = productId;
            ProviderId = providerId;
            PlayerId = playerId;
            OrderId = orderId;
            Receipt = receipt;
        }

        /// <summary>중복 지급 방지 키.</summary>
        public string TransactionId { get; }

        public string ProductId { get; }

        public string ProviderId { get; }

        public string PlayerId { get; }

        /// <summary>CreateOrderAsync가 준 주문 ID. 복구로 들어온 구매는 빈 문자열일 수 있다.</summary>
        public string OrderId { get; }

        /// <summary>스토어 영수증 원문. 서버가 검증한다.</summary>
        public string Receipt { get; }
    }

    public sealed class PurchaseGrant
    {
        public PurchaseGrant(string transactionId, string productId, bool alreadyGranted)
        {
            TransactionId = transactionId;
            ProductId = productId;
            AlreadyGranted = alreadyGranted;
        }

        public string TransactionId { get; }

        public string ProductId { get; }

        public bool AlreadyGranted { get; }
    }

    /// <summary>
    /// 게임 서버의 결제 API.
    /// - CreateOrderAsync: 결제 전에 주문을 만든다. 한정 상품은 여기서 남은 수량을 검사한다(클라이언트 버튼 막기는 보조 수단).
    /// - GrantAsync: 영수증을 검증하고 지급한다. 같은 거래 ID는 한 번만 지급하고, 다시 오면 "이미 지급됨"으로 성공을 돌려준다.
    /// 거절(품절, 영수증 검증 실패)은 ErrorKind.Backend, 통신 문제는 ErrorKind.Network로 돌려준다.
    /// </summary>
    public interface IPurchaseBackend
    {
        Awaitable<Result<PurchaseOrder>> CreateOrderAsync(string productId, string playerId);

        Awaitable<Result<PurchaseGrant>> GrantAsync(PurchaseGrantRequest request);
    }

    /// <summary>미지급 구매 대기열 저장소. 결제 결과는 지급 요청 전에 먼저 저장한다.</summary>
    public interface IPendingPurchaseStore
    {
        string Load();

        void Save(string data);
    }

    public sealed class FilePendingPurchaseStore : IPendingPurchaseStore
    {
        public FilePendingPurchaseStore(string path = null)
        {
            Path = path ?? System.IO.Path.Combine(Application.persistentDataPath, "platform-services", "pending-purchases.txt");
        }

        public string Path { get; }

        public string Load() => File.Exists(Path) ? File.ReadAllText(Path) : null;

        public void Save(string data)
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(Path, data);
        }
    }

    public sealed class MemoryPendingPurchaseStore : IPendingPurchaseStore
    {
        public string Data { get; set; }

        public string Load() => Data;

        public void Save(string data) => Data = data;
    }
}
