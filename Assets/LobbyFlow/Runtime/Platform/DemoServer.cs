using System;
using System.Collections.Generic;
using System.IO;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Purchase;
using UnityEngine;

namespace LobbyFlow.Platform
{
    /// <summary>
    /// 로비 데모의 게임 서버 흉내. 계정 검증, 광고 보상 지급, 결제 주문과 지급, 던전 클리어 보상을 맡고 잔액과 보유 상품을 갖는다.
    /// 실제 게임 서버처럼 기록이 남도록 파일에 저장한다(앱을 다시 켜도 사용자 ID, 잔액, 오늘 본 광고 수, 한정 상품 구매가 그대로).
    /// 클라이언트는 서버가 확인한 결과만 보여 준다. 실제 게임은 이 자리에 자기 서버 API를 둔다.
    /// </summary>
    public sealed class DemoServer : IAuthBackend, IAdRewardBackend, IPurchaseBackend
    {
        public const int AdReward = 30;
        public const int DailyAdLimit = 5;
        public const int StageClearReward = 20;

        public const string GemPack = "gem_100";
        public const string StarterPack = "starter_pack";
        public const string RemoveAds = "remove_ads";

        private const int GrantMemory = 300;
        private const float SessionSeconds = 7 * 24 * 3600f;

        private readonly string _path;
        private readonly Func<DateTime> _utcNow;
        private State _state;

        public DemoServer(string path = null, Func<DateTime> utcNow = null)
        {
            _path = path ?? Path.Combine(Application.persistentDataPath, "lobbyflow", "demo-server.json");
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _state = Load();
        }

        /// <summary>사용자의 잔액이나 보유 상품이 바뀌었다(서버가 알려 주는 흉내). 인자는 게임 사용자 ID.</summary>
        public event Action<string> PlayerChanged;

        // ------------------------------------------------------------ 개발자 메뉴 (저장하지 않음)

        /// <summary>서버에 닿지 않는다. 모든 요청이 Network로 실패한다.</summary>
        public bool Offline { get; set; }

        /// <summary>광고 보상·결제 지급 요청을 이 수만큼 받지 못한다(응답 없음). 클라이언트 자동 재시도 3회를 넘기면 "확인 중"이 된다.</summary>
        public int DropGrantRequests { get; set; }

        /// <summary>응답까지 걸리는 시간(초). 0이면 바로.</summary>
        public float ResponseSeconds { get; set; } = 0.3f;

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        // ------------------------------------------------------------ 조회

        public int GemsOf(string playerId) => Find(playerId)?.gems ?? 0;

        public bool OwnsRemoveAds(string playerId) => Find(playerId)?.removeAds ?? false;

        public bool BoughtStarter(string playerId) => Find(playerId)?.starter ?? false;

        public int AdsLeftToday(string playerId)
        {
            var player = Find(playerId);
            if (player == null) return DailyAdLimit;
            return player.adDay == Today ? Math.Max(0, DailyAdLimit - player.adCount) : DailyAdLimit;
        }

        /// <summary>이 계정에 묶인 게임 사용자 ID. 없으면 null.</summary>
        public string PlayerOf(string providerId, string providerUserId)
        {
            var key = Key(providerId, providerUserId);
            foreach (var link in _state.accounts)
            {
                if (link.key == key) return link.playerId;
            }

            return null;
        }

        /// <summary>상품을 보석으로 바꾸는 표. 실제 게임은 서버가 상품 정의를 갖는다.</summary>
        public static int GemsFor(string productId)
        {
            switch (productId)
            {
                case GemPack: return 100;
                case StarterPack: return 500;
                default: return 0;
            }
        }

        // ------------------------------------------------------------ 계정

        public Awaitable<Result<AuthVerification>> VerifyLoginAsync(AuthVerifyRequest request)
        {
            if (Offline) return Respond(Unreachable<AuthVerification>());
            if (string.IsNullOrEmpty(request?.Token) || string.IsNullOrEmpty(request.ProviderUserId))
            {
                return Respond(Result<AuthVerification>.Fail(ErrorKind.Backend, "Token rejected.", null, "INVALID_TOKEN"));
            }

            // 가짜 SDK 토큰(fake-token|사용자|번호[|expired])은 사용자와 만료를 확인한다.
            var parts = request.Token.Split('|');
            if (parts.Length >= 3 && parts[0] == "fake-token")
            {
                if (parts[1] != request.ProviderUserId)
                {
                    return Respond(Result<AuthVerification>.Fail(ErrorKind.Backend, "Token does not belong to this user.", null, "INVALID_TOKEN"));
                }

                if (parts.Length >= 4 && parts[3] == "expired")
                {
                    return Respond(Result<AuthVerification>.Fail(ErrorKind.Backend, "Token expired.", null, "TOKEN_EXPIRED"));
                }
            }

            var playerId = PlayerOf(request.ProviderId, request.ProviderUserId);
            var isNew = playerId == null;
            if (isNew)
            {
                playerId = $"player-{++_state.playerSequence:0000}";
                _state.accounts.Add(new AccountLink { key = Key(request.ProviderId, request.ProviderUserId), playerId = playerId });
                FindOrAdd(playerId);
                Save();
            }

            var session = "session-" + Guid.NewGuid().ToString("N").Substring(0, 12);
            return Respond(Result<AuthVerification>.Ok(new AuthVerification(playerId, session, SessionSeconds, isNew)));
        }

        /// <summary>
        /// 게스트 진행을 계정에 묶는다(계정 연결). 그 계정으로 로그인하면 같은 게임 사용자 ID가 된다.
        /// 이미 다른 진행이 묶인 계정이면 Backend(ACCOUNT_IN_USE).
        /// </summary>
        public Result LinkAccount(string playerId, string providerId, string providerUserId)
        {
            if (Offline) return Result.Fail(ErrorKind.Network, "Demo server unreachable (offline).");
            if (Find(playerId) == null) return Result.Fail(ErrorKind.Backend, $"Unknown player '{playerId}'.", null, "NO_PLAYER");

            var existing = PlayerOf(providerId, providerUserId);
            if (existing == playerId) return Result.Success;
            if (existing != null) return Result.Fail(ErrorKind.Backend, "This account already has progress.", null, "ACCOUNT_IN_USE");

            _state.accounts.Add(new AccountLink { key = Key(providerId, providerUserId), playerId = playerId });
            Save();
            return Result.Success;
        }

        // ------------------------------------------------------------ 광고 보상

        public Awaitable<Result<AdRewardGrant>> GrantAsync(AdRewardClaim claim)
        {
            if (Offline) return Respond(Unreachable<AdRewardGrant>());
            if (TryDropGrant()) return Respond(Unreachable<AdRewardGrant>());

            var player = Find(claim.PlayerId);
            if (player == null) return Respond(Result<AdRewardGrant>.Fail(ErrorKind.Backend, "Unknown player.", null, "NO_PLAYER"));

            if (player.granted.Contains(claim.WatchId))
            {
                return Respond(Result<AdRewardGrant>.Ok(new AdRewardGrant(claim.WatchId, claim.Placement, AdReward, true)));
            }

            if (player.adDay != Today)
            {
                player.adDay = Today;
                player.adCount = 0;
            }

            if (player.adCount >= DailyAdLimit)
            {
                return Respond(Result<AdRewardGrant>.Fail(ErrorKind.Backend, "Daily ad reward limit reached.", null, "DAILY_LIMIT"));
            }

            player.adCount++;
            player.gems += AdReward;
            Remember(player, claim.WatchId);
            Commit(player);
            return Respond(Result<AdRewardGrant>.Ok(new AdRewardGrant(claim.WatchId, claim.Placement, AdReward, false)));
        }

        // ------------------------------------------------------------ 결제

        public Awaitable<Result<PurchaseOrder>> CreateOrderAsync(string productId, string playerId)
        {
            if (Offline) return Respond(Unreachable<PurchaseOrder>());

            var player = Find(playerId);
            if (player == null) return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Backend, "Unknown player.", null, "NO_PLAYER"));

            switch (productId)
            {
                case GemPack:
                    break;
                case StarterPack when player.starter:
                    return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Backend, "Starter pack is once per account.", null, "SOLD_OUT"));
                case StarterPack:
                    break;
                case RemoveAds when player.removeAds:
                    return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Backend, "Already owned.", null, "ALREADY_OWNED"));
                case RemoveAds:
                    break;
                default:
                    return Respond(Result<PurchaseOrder>.Fail(ErrorKind.Backend, $"Unknown product '{productId}'.", null, "UNKNOWN_PRODUCT"));
            }

            var orderId = $"order-{++_state.orderSequence:00000}";
            Save();
            return Respond(Result<PurchaseOrder>.Ok(new PurchaseOrder(orderId, productId)));
        }

        public Awaitable<Result<PurchaseGrant>> GrantAsync(PurchaseGrantRequest request)
        {
            if (Offline) return Respond(Unreachable<PurchaseGrant>());
            if (TryDropGrant()) return Respond(Unreachable<PurchaseGrant>());

            var player = Find(request.PlayerId);
            if (player == null) return Respond(Result<PurchaseGrant>.Fail(ErrorKind.Backend, "Unknown player.", null, "NO_PLAYER"));

            if (player.granted.Contains(request.TransactionId))
            {
                return Respond(Result<PurchaseGrant>.Ok(new PurchaseGrant(request.TransactionId, request.ProductId, true)));
            }

            // 영수증 검증 흉내: 영수증에 거래 ID가 들어 있어야 한다.
            if (string.IsNullOrEmpty(request.Receipt) || !request.Receipt.Contains(request.TransactionId))
            {
                return Respond(Result<PurchaseGrant>.Fail(ErrorKind.Backend, "Receipt verification failed.", null, "INVALID_RECEIPT"));
            }

            switch (request.ProductId)
            {
                case StarterPack:
                    player.starter = true;
                    break;
                case RemoveAds:
                    player.removeAds = true;
                    break;
            }

            player.gems += GemsFor(request.ProductId);
            Remember(player, request.TransactionId);
            Commit(player);
            return Respond(Result<PurchaseGrant>.Ok(new PurchaseGrant(request.TransactionId, request.ProductId, false)));
        }

        // ------------------------------------------------------------ 던전

        /// <summary>던전 클리어 보상. 같은 clearId는 한 번만 준다(응답 유실 뒤 다시 보내도 안전).</summary>
        public Awaitable<Result<int>> ClearStageAsync(string playerId, string chapterId, string clearId)
        {
            if (Offline) return Respond(Unreachable<int>());

            var player = Find(playerId);
            if (player == null) return Respond(Result<int>.Fail(ErrorKind.Backend, "Unknown player.", null, "NO_PLAYER"));
            if (player.granted.Contains(clearId)) return Respond(Result<int>.Ok(StageClearReward));

            player.gems += StageClearReward;
            player.clears++;
            Remember(player, clearId);
            Commit(player);
            return Respond(Result<int>.Ok(StageClearReward));
        }

        /// <summary>서버 기록을 모두 지운다(개발자 메뉴, 테스트).</summary>
        public void ResetAll()
        {
            _state = new State();
            Offline = false;
            DropGrantRequests = 0;
            Save();
        }

        // ------------------------------------------------------------ 내부

        private string Today => _utcNow().ToString("yyyy-MM-dd");

        private static string Key(string providerId, string providerUserId) => providerId + ":" + providerUserId;

        private static Result<T> Unreachable<T>() => Result<T>.Fail(ErrorKind.Network, "Demo server unreachable.");

        private bool TryDropGrant()
        {
            if (DropGrantRequests <= 0) return false;
            DropGrantRequests--;
            return true;
        }

        private PlayerRecord Find(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return null;
            foreach (var player in _state.players)
            {
                if (player.id == playerId) return player;
            }

            return null;
        }

        private PlayerRecord FindOrAdd(string playerId)
        {
            var player = Find(playerId);
            if (player != null) return player;
            player = new PlayerRecord { id = playerId };
            _state.players.Add(player);
            return player;
        }

        private static void Remember(PlayerRecord player, string grantId)
        {
            player.granted.Add(grantId);
            if (player.granted.Count > GrantMemory) player.granted.RemoveAt(0);
        }

        private void Commit(PlayerRecord player)
        {
            Save();
            PlayerChanged?.Invoke(player.id);
        }

        private Awaitable<Result<T>> Respond<T>(Result<T> result)
        {
            if (ResponseSeconds <= 0f) return AwaitableUtil.Completed(result);
            return RespondLaterAsync(result);
        }

        private async Awaitable<Result<T>> RespondLaterAsync<T>(Result<T> result)
        {
            await Delay(ResponseSeconds);
            return result;
        }

        private State Load()
        {
            try
            {
                if (File.Exists(_path))
                {
                    var state = JsonUtility.FromJson<State>(File.ReadAllText(_path));
                    if (state != null) return state;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[LobbyFlow] 데모 서버 기록을 읽지 못해 새로 시작한다: {e.Message}");
            }

            return new State();
        }

        private void Save()
        {
            try
            {
                var directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(_path, JsonUtility.ToJson(_state));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        [Serializable]
        private sealed class State
        {
            public int playerSequence;
            public int orderSequence;
            public List<AccountLink> accounts = new();
            public List<PlayerRecord> players = new();
        }

        [Serializable]
        private sealed class AccountLink
        {
            public string key;
            public string playerId;
        }

        [Serializable]
        private sealed class PlayerRecord
        {
            public string id;
            public int gems;
            public string adDay;
            public int adCount;
            public bool starter;
            public bool removeAds;
            public int clears;
            public List<string> granted = new();
        }
    }
}
