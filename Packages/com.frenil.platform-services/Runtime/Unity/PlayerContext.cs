using System;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 현재 사용자 ID. 광고 보상과 결제 지급이 서버 요청에 쓴다.
    /// 계정 패키지가 설치돼 있으면 로그인 결과로 채우고, 없으면 게임 코드가 채운다.
    /// </summary>
    public interface IPlayerContext
    {
        /// <summary>로그인 전이면 null.</summary>
        string PlayerId { get; }

        event Action<string> PlayerIdChanged;
    }

    public sealed class PlayerContext : IPlayerContext
    {
        public string PlayerId { get; private set; }

        public event Action<string> PlayerIdChanged;

        public void SetPlayerId(string playerId)
        {
            if (string.Equals(PlayerId, playerId, StringComparison.Ordinal)) return;
            PlayerId = playerId;
            PlayerIdChanged?.Invoke(playerId);
        }

        internal void Reset()
        {
            PlayerId = null;
            PlayerIdChanged = null;
        }
    }
}
