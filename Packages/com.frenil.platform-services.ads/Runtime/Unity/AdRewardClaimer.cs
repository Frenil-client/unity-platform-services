using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>서버에 보내는 보상 지급 요청.</summary>
    public sealed class AdRewardClaim
    {
        public AdRewardClaim(string watchId, string placement, string providerId, string playerId)
        {
            WatchId = watchId;
            Placement = placement;
            ProviderId = providerId;
            PlayerId = playerId;
        }

        /// <summary>중복 지급 방지 키. 같은 시청의 재요청은 같은 값이다.</summary>
        public string WatchId { get; }

        public string Placement { get; }

        public string ProviderId { get; }

        public string PlayerId { get; }
    }

    /// <summary>서버가 확인한 지급 결과.</summary>
    public sealed class AdRewardGrant
    {
        public AdRewardGrant(string watchId, string placement, int amount, bool alreadyGranted)
        {
            WatchId = watchId;
            Placement = placement;
            Amount = amount;
            AlreadyGranted = alreadyGranted;
        }

        public string WatchId { get; }

        public string Placement { get; }

        public int Amount { get; }

        /// <summary>이전 요청에서 이미 지급됐다(응답만 유실됐던 경우). 클라이언트는 성공으로 처리한다.</summary>
        public bool AlreadyGranted { get; }
    }

    /// <summary>
    /// 게임 서버의 광고 보상 지급 API. 같은 시청 ID는 한 번만 지급하고, 다시 오면 "이미 지급됨"으로 성공을 돌려줘야 한다.
    /// 거절(한도 초과 등)은 ErrorKind.Backend, 통신 문제는 ErrorKind.Network로 돌려준다.
    /// </summary>
    public interface IAdRewardBackend
    {
        Awaitable<Result<AdRewardGrant>> GrantAsync(AdRewardClaim claim);
    }

    /// <summary>보상 대기열 저장소. 지급 요청 전에 먼저 저장해 앱이 꺼져도 다음 실행 때 이어서 보낸다.</summary>
    public interface IRewardClaimStore
    {
        string Load();

        void Save(string data);
    }

    public sealed class FileRewardClaimStore : IRewardClaimStore
    {
        public FileRewardClaimStore(string path = null)
        {
            Path = path ?? System.IO.Path.Combine(Application.persistentDataPath, "platform-services", "ad-reward-claims.txt");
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

    public sealed class MemoryRewardClaimStore : IRewardClaimStore
    {
        public string Data { get; set; }

        public string Load() => Data;

        public void Save(string data) => Data = data;
    }

    /// <summary>
    /// 광고 보상 지급 요청 (SPEC 6.3).
    /// 끝까지 본 광고만 받는다. 요청을 디스크에 먼저 저장한 뒤 서버에 보내고, 서버가 확인한 것만 지운다.
    /// 응답이 없으면 같은 시청 ID로 자동 재시도하고, 재시도를 다 쓰면 Pending으로 돌려준다. 남은 요청은 ProcessPendingAsync로 다시 보낸다.
    /// </summary>
    public sealed class AdRewardClaimer
    {
        private readonly IAdRewardBackend _backend;
        private readonly IRewardClaimStore _store;
        private readonly RewardClaimQueue _queue;
        private readonly Func<DateTime> _utcNow;
        private readonly Func<float, Awaitable> _delay;
        private readonly float _requestTimeoutSeconds;
        private bool _processing;
        private int _lastGranted;

        public AdRewardClaimer(
            IAdRewardBackend backend,
            IRewardClaimStore store,
            RewardClaimPolicy policy = null,
            float requestTimeoutSeconds = 10f,
            Func<DateTime> utcNow = null,
            Func<float, Awaitable> delay = null)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _requestTimeoutSeconds = requestTimeoutSeconds;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _delay = delay ?? AwaitableUtil.RealtimeDelay;
            _queue = RewardClaimQueue.Deserialize(LoadSafe(), policy);
        }

        /// <summary>대기 중인 보상을 나중에 받았을 때(ProcessPendingAsync) 알린다. 게임은 여기서 보상을 화면에 반영한다.</summary>
        public event Action<AdRewardGrant> Granted;

        public IReadOnlyList<RewardClaim> Pending => _queue.Items;

        private long Now => _utcNow().Ticks;

        /// <summary>
        /// 광고 시청 결과로 보상을 요청한다.
        /// 성공: 서버가 지급을 확인함(AlreadyGranted면 이전 요청에서 지급됨). Pending: 확인 중, 대기열에 남음.
        /// Backend: 서버가 거절함. Cancelled: 끝까지 보지 않음. NotReady: 사용자 ID 없음.
        /// </summary>
        public async Awaitable<Result<AdRewardGrant>> ClaimAsync(AdShowResult shown, string playerId)
        {
            if (shown == null) throw new ArgumentNullException(nameof(shown));

            if (shown.Outcome != AdShowOutcome.Completed)
            {
                return Result<AdRewardGrant>.Fail(ErrorKind.Cancelled, "The ad was closed before the reward.");
            }

            if (string.IsNullOrEmpty(playerId))
            {
                return Result<AdRewardGrant>.Fail(ErrorKind.NotReady,
                    "No player id. Set PlatformServices.Player (or sign in) before claiming rewards.");
            }

            if (_queue.Add(new RewardClaim(shown.WatchId, shown.Placement, shown.ProviderId, playerId, Now)))
            {
                Save();
            }

            return await SendWithRetryAsync(shown.WatchId);
        }

        /// <summary>
        /// 대기 중인 보상을 모두 다시 보낸다. PlatformAds.ConfigureRewards로 연결했으면 로그인할 때(사용자가 바뀔 때) 스스로 부른다.
        /// 게임은 유저가 재시도를 고를 때 부른다. 이미 돌고 있으면 그것이 끝나기를 기다려 그 결과를 돌려준다.
        /// 지급이 확인된 건마다 Granted를 알린다. 돌려주는 값은 지급이 확인된 수.
        /// </summary>
        public async Awaitable<int> ProcessPendingAsync()
        {
            if (_processing)
            {
                while (_processing) await Awaitable.NextFrameAsync();
                return _lastGranted;
            }

            _processing = true;
            var granted = 0;
            try
            {
                _queue.ResumeAll(Now);
                Save();

                var ids = new List<string>();
                foreach (var item in _queue.Items) ids.Add(item.WatchId);

                foreach (var id in ids)
                {
                    var result = await SendWithRetryAsync(id);
                    if (!result.IsSuccess) continue;
                    granted++;
                    Granted?.Invoke(result.Value);
                }
            }
            finally
            {
                _lastGranted = granted;
                _processing = false;
            }

            return granted;
        }

        /// <summary>
        /// 대기 보상이 있으면 다시 보낸다. 결과는 Granted로만 알린다.
        /// nextFrame이면 한 프레임 뒤에 시작해, 연결 직후 게임이 Granted를 구독할 틈을 준다.
        /// </summary>
        internal async void ProcessPendingInBackground(bool nextFrame)
        {
            try
            {
                if (nextFrame) await Awaitable.NextFrameAsync();
                if (_queue.Items.Count == 0) return;
                await ProcessPendingAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private async Awaitable<Result<AdRewardGrant>> SendWithRetryAsync(string watchId)
        {
            while (true)
            {
                var claim = _queue.Find(watchId);
                if (claim == null)
                {
                    return Result<AdRewardGrant>.Fail(ErrorKind.Backend, $"Claim '{watchId}' is no longer pending.");
                }

                var result = await SendOnceAsync(claim);
                if (result.IsSuccess)
                {
                    _queue.Remove(watchId);
                    Save();
                    // 분석 패키지를 참조하지 않고 공통 이벤트 통로로 내보낸다 (SPEC 5.6).
                    PlatformEvents.Emit(AdsCategory.Id, PlatformEvents.Names.AdRewardGranted, new Dictionary<string, object>
                    {
                        { "placement", claim.Placement },
                        { "provider", claim.ProviderId },
                        { "amount", result.Value.Amount },
                    });
                    return result;
                }

                var failure = result.Error.Kind == ErrorKind.Backend ? ClaimFailure.Rejected : ClaimFailure.Retriable;
                var state = _queue.MarkFailed(watchId, failure, Now);
                Save();

                if (state == ClaimState.Removed) return result;

                if (state == ClaimState.AwaitingUser)
                {
                    return Result<AdRewardGrant>.Fail(new ServiceError(ErrorKind.Pending,
                        $"Reward is pending. It will be granted when the server confirms. Last: {result.Error.Message}",
                        result.Error.ProviderId, result.Error.SdkCode));
                }

                var waitSeconds = (float)Math.Max(0, TimeSpan.FromTicks(claim.NextAttemptTicks - Now).TotalSeconds);
                await _delay(waitSeconds);
            }
        }

        private async Awaitable<Result<AdRewardGrant>> SendOnceAsync(RewardClaim claim)
        {
            var request = new AdRewardClaim(claim.WatchId, claim.Placement, claim.ProviderId, claim.PlayerId);
            try
            {
                var timeout = _requestTimeoutSeconds;
                return await AwaitableUtil.WithTimeout(
                    _backend.GrantAsync(request),
                    timeout,
                    () => Result<AdRewardGrant>.Fail(ErrorKind.Network, $"Reward request timed out after {timeout:0.#}s."),
                    _delay);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return Result<AdRewardGrant>.Fail(ErrorKind.Network, e.Message);
            }
        }

        private string LoadSafe()
        {
            try
            {
                return _store.Load();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        private void Save()
        {
            try
            {
                _store.Save(_queue.Serialize());
            }
            catch (Exception e)
            {
                // 저장 실패는 지급을 막지 않는다. 다음 실행 때 이어서 보내지 못할 수 있음을 남긴다.
                Debug.LogException(e);
            }
        }
    }
}
