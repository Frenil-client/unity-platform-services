namespace Frenil.PlatformServices
{
    /// <summary>제공사 팩토리에 넘기는 값.</summary>
    public sealed class ProviderContext
    {
        public ProviderContext(string categoryId, string providerId, ProviderSettings settings, IPlayerContext player)
        {
            CategoryId = categoryId;
            ProviderId = providerId;
            Settings = settings;
            Player = player;
        }

        public string CategoryId { get; }

        public string ProviderId { get; }

        /// <summary>프로필에 연결된 설정 에셋. 없으면 null.</summary>
        public ProviderSettings Settings { get; }

        public IPlayerContext Player { get; }

        /// <summary>설정 에셋을 원하는 타입으로 읽는다. 없거나 타입이 다르면 null.</summary>
        public T GetSettings<T>() where T : ProviderSettings => Settings as T;
    }
}
