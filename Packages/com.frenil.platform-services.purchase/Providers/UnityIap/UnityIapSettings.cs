using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices.Purchase.UnityIap
{
    /// <summary>
    /// Unity IAP 제공사 설정. 게임이 파는 상품 목록이다. 상품 ID와 스토어 상품 ID는 공개돼도 되는 값이라 에셋에 둔다.
    /// 이름과 가격은 스토어가 돌려준 값을 쓴다(현지화). Google Play 라이선스 키 같은 비밀 값은 두지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Purchase/Unity IAP Settings", fileName = "UnityIapSettings")]
    public sealed class UnityIapSettings : ProviderSettings
    {
        [Serializable]
        public sealed class Product
        {
            [Tooltip("게임 코드와 서버가 쓰는 공통 상품 ID. 예: gem_100")]
            public string Id = "gem_100";

            [Tooltip("Google Play Console의 상품 ID. 비우면 공통 상품 ID를 쓴다.")]
            public string GooglePlayId;

            public ProductType Type = ProductType.Consumable;
        }

        [SerializeField] private List<Product> products = new List<Product>();

        [Tooltip("스토어 연결과 상품 조회를 기다리는 최대 시간(초).")]
        [SerializeField] private float timeoutSeconds = 15f;

        public IReadOnlyList<Product> Products => products;

        public float TimeoutSeconds => timeoutSeconds > 0f ? timeoutSeconds : 15f;

        /// <summary>현재 플랫폼에서 이 상품에 쓸 스토어 상품 ID.</summary>
        public static string ResolveStoreId(Product product)
        {
            if (product == null) return null;
#if UNITY_ANDROID
            if (!string.IsNullOrWhiteSpace(product.GooglePlayId)) return product.GooglePlayId.Trim();
#endif
            return product.Id?.Trim();
        }

#if UNITY_EDITOR
        /// <summary>설정 창의 "샘플 상품 채우기". 가짜 스토어와 같은 상품 3개를 넣는다.</summary>
        public void FillSampleProducts()
        {
            products.Clear();
            products.Add(new Product { Id = "gem_100", Type = ProductType.Consumable });
            products.Add(new Product { Id = "starter_pack", Type = ProductType.Consumable });
            products.Add(new Product { Id = "remove_ads", Type = ProductType.NonConsumable });
        }
#endif
    }
}
