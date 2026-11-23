using System;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 데모용 보석 지갑. 사용자 ID마다 PlayerPrefs에 둔다.
    /// 실제 게임은 지급을 확인한 서버가 잔액을 갖고 클라이언트는 받아서 보여 주기만 한다.
    /// 이 데모는 서버가 프로세스 안의 가짜 서버라 앱을 다시 켜면 서버 기록이 사라지므로, 잔액만 기기에 남긴다.
    /// </summary>
    public sealed class GemWallet
    {
        private const string KeyPrefix = "lobbyflow.gems.";
        private const string GrantPrefix = "lobbyflow.granted.";

        /// <summary>잔액이 바뀌었다(지급, 사용자 바뀜).</summary>
        public event Action<int> Changed;

        public string PlayerId { get; private set; }

        public int Balance { get; private set; }

        /// <summary>로그인한 사용자의 잔액을 읽는다. 로그아웃이면 0.</summary>
        public void Bind(string playerId)
        {
            PlayerId = playerId;
            Balance = string.IsNullOrEmpty(playerId) ? 0 : PlayerPrefs.GetInt(KeyPrefix + playerId, 0);
            Changed?.Invoke(Balance);
        }

        /// <summary>
        /// 서버가 확인한 지급만 더한다. grantId(거래 ID, 광고 시청 ID)마다 한 번만 더한다.
        /// 구매 확정만 다시 하는 복구, 응답 유실 뒤 "이미 지급됨" 같은 경로로 같은 지급이 다시 알려져도 두 번 더하지 않는다.
        /// 사용자 ID가 다르면(지급 사이에 계정이 바뀜) 그 사용자 잔액에 더한다.
        /// </summary>
        public void Add(string playerId, string grantId, int amount, string reason)
        {
            if (string.IsNullOrEmpty(playerId) || amount <= 0) return;

            if (!string.IsNullOrEmpty(grantId))
            {
                var grantKey = GrantPrefix + grantId;
                if (PlayerPrefs.HasKey(grantKey))
                {
                    LobbyLog.Info($"보석 지급 건너뜀(이미 더함): {grantId} ({reason})");
                    return;
                }

                PlayerPrefs.SetInt(grantKey, 1);
            }

            var key = KeyPrefix + playerId;
            var next = PlayerPrefs.GetInt(key, 0) + amount;
            PlayerPrefs.SetInt(key, next);
            PlayerPrefs.Save();
            LobbyLog.Info($"보석 +{amount} ({reason}) → {next}, 사용자 {playerId}");

            if (playerId != PlayerId) return;
            Balance = next;
            Changed?.Invoke(Balance);
        }
    }
}
