using System;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 보석 잔액 표시. 잔액은 서버(DemoServer)가 갖고, 클라이언트는 서버가 확인한 값을 보여 주기만 한다.
    /// 광고 보상, 구매(직접과 복구), 던전 클리어 모두 서버가 지급하면서 잔액을 바꾸므로, 같은 지급이 두 번 알려져도 두 번 더해지지 않는다.
    /// </summary>
    public sealed class GemWallet
    {
        private DemoServer _server;

        /// <summary>잔액이 바뀌었다(지급, 사용자 바뀜).</summary>
        public event Action<int> Changed;

        public string PlayerId { get; private set; }

        public int Balance { get; private set; }

        internal void Attach(DemoServer server)
        {
            if (_server != null) _server.PlayerChanged -= OnPlayerChanged;
            _server = server;
            if (_server != null) _server.PlayerChanged += OnPlayerChanged;
        }

        /// <summary>로그인한 사용자의 잔액을 보여 준다. 로그아웃이면 0.</summary>
        public void Bind(string playerId)
        {
            PlayerId = playerId;
            Refresh();
        }

        private void OnPlayerChanged(string playerId)
        {
            if (playerId == PlayerId) Refresh();
        }

        private void Refresh()
        {
            Balance = string.IsNullOrEmpty(PlayerId) || _server == null ? 0 : _server.GemsOf(PlayerId);
            Changed?.Invoke(Balance);
        }
    }
}
