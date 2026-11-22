using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 컴파일된 제공사가 자기 팩토리를 등록하는 곳.
    /// 제공사 어셈블리는 [RuntimeInitializeOnLoadMethod(SubsystemRegistration)]에서 Register를 부른다.
    /// SDK가 없어 컴파일되지 않은 제공사는 등록도 없다.
    /// </summary>
    public static class ProviderRegistry
    {
        private static readonly Dictionary<(string category, string provider), Func<ProviderContext, IProvider>> s_factories =
            new Dictionary<(string, string), Func<ProviderContext, IProvider>>();

        /// <summary>같은 키로 다시 등록하면 덮어쓴다 (도메인 리로드를 끈 에디터에서도 안전).</summary>
        public static void Register(string categoryId, string providerId, Func<ProviderContext, IProvider> factory)
        {
            if (string.IsNullOrEmpty(categoryId)) throw new ArgumentException("Category id is empty.", nameof(categoryId));
            if (string.IsNullOrEmpty(providerId)) throw new ArgumentException("Provider id is empty.", nameof(providerId));
            s_factories[(categoryId, providerId)] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public static bool IsRegistered(string categoryId, string providerId)
        {
            return s_factories.ContainsKey((categoryId, providerId));
        }

        public static IReadOnlyList<string> GetProviderIds(string categoryId)
        {
            var ids = new List<string>();
            foreach (var key in s_factories.Keys)
            {
                if (key.category == categoryId) ids.Add(key.provider);
            }

            ids.Sort(StringComparer.Ordinal);
            return ids;
        }

        internal static IProvider Create(ProviderContext context)
        {
            if (!s_factories.TryGetValue((context.CategoryId, context.ProviderId), out var factory))
            {
                throw new InvalidOperationException($"Provider '{context.CategoryId}/{context.ProviderId}' is not registered.");
            }

            return factory(context);
        }

        internal static void Unregister(string categoryId, string providerId)
        {
            s_factories.Remove((categoryId, providerId));
        }
    }
}
