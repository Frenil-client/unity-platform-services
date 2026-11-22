using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices
{
    [Serializable]
    public sealed class ProviderEntry
    {
        [SerializeField] private string providerId;
        [SerializeField] private ProviderSettings settings;

        public ProviderEntry(string providerId, ProviderSettings settings = null)
        {
            this.providerId = providerId;
            this.settings = settings;
        }

        public string ProviderId => providerId;

        public ProviderSettings Settings => settings;
    }

    [Serializable]
    public sealed class CategoryEntry
    {
        [SerializeField] private string categoryId;
        [SerializeField] private List<ProviderEntry> providers = new List<ProviderEntry>();

        public CategoryEntry(string categoryId)
        {
            this.categoryId = categoryId;
        }

        public string CategoryId => categoryId;

        /// <summary>순서가 우선순위다.</summary>
        public List<ProviderEntry> Providers => providers;
    }

    /// <summary>
    /// 빌드 대상 하나의 설정. 카테고리마다 쓸 제공사 목록(순서 = 우선순위)과 제공사별 설정 에셋을 가진다.
    /// </summary>
    [CreateAssetMenu(menuName = "Frenil/Platform Services/Profile", fileName = "PlatformServicesProfile")]
    public sealed class PlatformServicesProfile : ScriptableObject
    {
        private static readonly IReadOnlyList<ProviderEntry> s_empty = new List<ProviderEntry>();

        [SerializeField] private List<CategoryEntry> categories = new List<CategoryEntry>();

        public IReadOnlyList<CategoryEntry> Categories => categories;

        public IReadOnlyList<ProviderEntry> GetProviders(string categoryId)
        {
            var entry = Find(categoryId);
            return entry == null ? s_empty : entry.Providers;
        }

        /// <summary>카테고리의 제공사 목록을 통째로 바꾼다. 설정 창과 테스트가 쓴다.</summary>
        public void SetProviders(string categoryId, IEnumerable<ProviderEntry> providers)
        {
            var entry = Find(categoryId);
            if (entry == null)
            {
                entry = new CategoryEntry(categoryId);
                categories.Add(entry);
            }

            entry.Providers.Clear();
            if (providers != null) entry.Providers.AddRange(providers);
        }

        private CategoryEntry Find(string categoryId)
        {
            foreach (var entry in categories)
            {
                if (entry != null && entry.CategoryId == categoryId) return entry;
            }

            return null;
        }
    }
}
