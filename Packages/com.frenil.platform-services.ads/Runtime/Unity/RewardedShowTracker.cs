using System;
using UnityEngine;

namespace Frenil.PlatformServices.Ads
{
    /// <summary>
    /// 보상형 광고 한 번의 표시 결과를 SDK 콜백(보상, 닫힘, 실패)으로부터 정한다. 제공사 어댑터가 함께 쓴다.
    /// - 콜백은 어느 스레드에서 와도 된다. 메인 스레드로 넘긴 뒤 상태를 바꾼다.
    /// - 보상 콜백이 닫힘보다 늦게 올 수 있어, 닫힌 뒤 RewardGraceSeconds 동안 보상을 기다린다.
    /// - 닫힘 콜백이 끝내 오지 않으면 CloseTimeoutSeconds 뒤에 결과를 정한다. 보상을 받았으면 Completed, 아니면 실패.
    /// </summary>
    public sealed class RewardedShowTracker
    {
        private readonly string _providerId;
        private readonly string _sdkToken;
        private readonly Func<float, Awaitable> _delay;
        private readonly AwaitableCompletionSource<Result<AdProviderShowResult>> _source =
            new AwaitableCompletionSource<Result<AdProviderShowResult>>();

        private bool _rewarded;
        private bool _closed;

        public RewardedShowTracker(string providerId, string sdkToken, Func<float, Awaitable> delay = null)
        {
            _providerId = providerId;
            _sdkToken = sdkToken;
            _delay = delay ?? AwaitableUtil.RealtimeDelay;
        }

        /// <summary>닫힌 뒤 보상 콜백을 기다리는 시간(초).</summary>
        public static float RewardGraceSeconds { get; set; } = 0.5f;

        /// <summary>표시 시작부터 닫힘 콜백을 기다리는 최대 시간(초).</summary>
        public static float CloseTimeoutSeconds { get; set; } = 300f;

        /// <summary>표시 결과. 제공사의 ShowRewardedAsync가 이것을 돌려준다.</summary>
        public Awaitable<Result<AdProviderShowResult>> Completion => _source.Awaitable;

        public bool IsDone { get; private set; }

        /// <summary>SDK에 표시를 요청한 직후 부른다. 닫힘 콜백 누락을 감시한다.</summary>
        public void StartWatchdog()
        {
            if (!IsDone) _ = WatchdogAsync();
        }

        public void OnRewarded() => MainThread.Post(() =>
        {
            if (IsDone) return;
            _rewarded = true;
            if (_closed) Complete(AdShowOutcome.Completed);
        });

        public void OnClosed() => MainThread.Post(() =>
        {
            if (IsDone || _closed) return;
            _closed = true;
            if (_rewarded) Complete(AdShowOutcome.Completed);
            else _ = GraceAsync();
        });

        public void OnFailed(string message, string sdkCode) => MainThread.Post(() =>
        {
            if (IsDone) return;
            Fail(message ?? "Show failed.", sdkCode);
        });

        private async Awaitable GraceAsync()
        {
            await _delay(RewardGraceSeconds);
            if (!IsDone) Complete(_rewarded ? AdShowOutcome.Completed : AdShowOutcome.Closed);
        }

        private async Awaitable WatchdogAsync()
        {
            await _delay(CloseTimeoutSeconds);
            if (IsDone) return;

            if (_rewarded)
            {
                if (Debug.isDebugBuild)
                {
                    Debug.LogWarning($"[PlatformServices.Ads] '{_providerId}' close callback did not arrive. Treated as completed because the reward callback arrived.");
                }

                Complete(AdShowOutcome.Completed);
                return;
            }

            Fail($"Close callback did not arrive within {CloseTimeoutSeconds:0.#}s.", "CLOSE_TIMEOUT");
        }

        private void Complete(AdShowOutcome outcome)
        {
            IsDone = true;
            _source.TrySetResult(Result<AdProviderShowResult>.Ok(new AdProviderShowResult(outcome, _sdkToken)));
        }

        private void Fail(string message, string sdkCode)
        {
            IsDone = true;
            _source.TrySetResult(Result<AdProviderShowResult>.Fail(ErrorKind.Sdk, message, _providerId, sdkCode));
        }
    }
}
