using System;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Auth.Fake
{
    /// <summary>
    /// 가짜 계정 SDK의 상태. 실제 SDK처럼 앱(서비스)이 다시 만들어져도 SDK 쪽 로그인이 남는다.
    /// </summary>
    public static class FakeAuthAccount
    {
        private static int s_tokenSerial;

        /// <summary>SDK에 로그인된 사용자. 없으면 null.</summary>
        public static string CurrentUserId { get; internal set; }

        public static bool IsAnonymous { get; internal set; }

        /// <summary>SDK 로그인 창을 연 횟수.</summary>
        public static int InteractiveCount { get; internal set; }

        internal static int NextTokenSerial() => ++s_tokenSerial;

        /// <summary>테스트와 샘플이 SDK 상태를 지운다.</summary>
        public static void Reset()
        {
            CurrentUserId = null;
            IsAnonymous = false;
            InteractiveCount = 0;
            s_tokenSerial = 0;
        }
    }

    /// <summary>
    /// SDK 없이 동작하는 가짜 계정 제공사. 창 없는 로그인은 익명 사용자를 만든다(Firebase 익명 로그인과 같다).
    /// 창 취소, SDK 실패, 창이 필요한 상태, 만료된 토큰, 다른 계정으로 바뀜을 재현한다.
    /// 토큰 형식: fake-token|사용자ID|번호[|expired]. 가짜 서버가 이 형식을 검증한다.
    /// </summary>
    public sealed class FakeAuthProvider : AuthProviderBase
    {
        public static readonly string Id = "fake";

        private static FakeAuthProvider s_latest;
        private static int s_anonymousSequence;

        [Preserve]
        public FakeAuthProvider(ProviderContext context)
            : base(context)
        {
            s_latest = this;
        }

        /// <summary>가장 최근에 만들어진 인스턴스. 샘플이 실행 중에 시나리오를 바꿀 때 쓴다.</summary>
        public static FakeAuthProvider Latest => s_latest;

        public bool FailInitialize { get; set; }

        /// <summary>사용자가 로그인 창을 닫는다.</summary>
        public bool CancelSignIn { get; set; }

        /// <summary>SDK 로그인이 실패한다.</summary>
        public bool FailSignIn { get; set; }

        /// <summary>창 없는 로그인을 막는다(SDK 로그인이 없으면 NotReady INTERACTION_REQUIRED). 익명 로그인을 쓰지 않는 제공사 흉내.</summary>
        public bool RequireInteraction { get; set; }

        /// <summary>다음 N번 발급하는 토큰을 만료된 토큰으로 준다.</summary>
        public int ExpiredTokenCount { get; set; }

        /// <summary>로그인 창에서 고를 계정. 비우면 새 계정.</summary>
        public string InteractiveUserId { get; set; }

        /// <summary>로그인 창이 떠 있는 시간(창 있는 로그인만).</summary>
        public float SignInDelaySeconds { get; set; }

        /// <summary>창 없는 로그인(자동 로그인)이 걸리는 시간.</summary>
        public float SilentDelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public void ResetScenario()
        {
            FailInitialize = false;
            CancelSignIn = false;
            FailSignIn = false;
            RequireInteraction = false;
            ExpiredTokenCount = 0;
            InteractiveUserId = null;
            SignInDelaySeconds = 0f;
            SilentDelaySeconds = 0f;
        }

        /// <summary>SDK 쪽 계정이 바뀐 상황(다른 Steam 계정으로 다시 로그인 등). 다음 창 없는 로그인부터 이 계정이다.</summary>
        public static void SwitchAccount(string userId, bool anonymous = false)
        {
            FakeAuthAccount.CurrentUserId = userId;
            FakeAuthAccount.IsAnonymous = anonymous;
        }

        public override Awaitable<Result> InitializeAsync()
        {
            return AwaitableUtil.Completed(FailInitialize
                ? Result.Fail(ErrorKind.Sdk, "Fake auth initialize failure.", ProviderId, "FAKE_INIT")
                : Result.Success);
        }

        public override Awaitable<Result<ProviderCredential>> SignInAsync(bool interactive)
        {
            var delay = interactive ? SignInDelaySeconds : SilentDelaySeconds;
            if (delay > 0f) return SignInLaterAsync(interactive, delay);
            return AwaitableUtil.Completed(SignInNow(interactive));
        }

        private async Awaitable<Result<ProviderCredential>> SignInLaterAsync(bool interactive, float delay)
        {
            await Delay(delay);
            return SignInNow(interactive);
        }

        private Result<ProviderCredential> SignInNow(bool interactive)
        {
            if (FailSignIn) return Result<ProviderCredential>.Fail(ErrorKind.Sdk, "Fake SDK sign-in failure.", ProviderId, "FAKE_SIGN_IN");

            if (!interactive)
            {
                if (FakeAuthAccount.CurrentUserId != null) return Result<ProviderCredential>.Ok(Issue());

                if (RequireInteraction)
                {
                    return Result<ProviderCredential>.Fail(ErrorKind.NotReady, "Sign-in window is required.", ProviderId,
                        "INTERACTION_REQUIRED");
                }

                FakeAuthAccount.CurrentUserId = $"anon-{++s_anonymousSequence:000}-{Guid.NewGuid().ToString("N").Substring(0, 6)}";
                FakeAuthAccount.IsAnonymous = true;
                return Result<ProviderCredential>.Ok(Issue());
            }

            FakeAuthAccount.InteractiveCount++;
            if (CancelSignIn) return Result<ProviderCredential>.Fail(ErrorKind.Cancelled, "User closed the fake sign-in window.", ProviderId);

            FakeAuthAccount.CurrentUserId = string.IsNullOrEmpty(InteractiveUserId)
                ? "user-" + Guid.NewGuid().ToString("N").Substring(0, 8)
                : InteractiveUserId;
            FakeAuthAccount.IsAnonymous = false;
            return Result<ProviderCredential>.Ok(Issue());
        }

        public override Awaitable<Result<ProviderCredential>> GetCredentialAsync(bool forceRefresh)
        {
            if (FakeAuthAccount.CurrentUserId == null)
            {
                return AwaitableUtil.Completed(Result<ProviderCredential>.Fail(ErrorKind.NotReady, "Fake SDK is not signed in.", ProviderId));
            }

            // 새로 고침은 만료되지 않은 토큰을 준다. 그래도 남은 만료 횟수가 있으면 그대로 만료 토큰.
            return AwaitableUtil.Completed(Result<ProviderCredential>.Ok(Issue()));
        }

        public override Awaitable<Result> SignOutAsync()
        {
            FakeAuthAccount.CurrentUserId = null;
            FakeAuthAccount.IsAnonymous = false;
            return AwaitableUtil.Completed(Result.Success);
        }

        private ProviderCredential Issue()
        {
            var userId = FakeAuthAccount.CurrentUserId;
            var token = $"fake-token|{userId}|{FakeAuthAccount.NextTokenSerial()}";
            if (ExpiredTokenCount > 0)
            {
                ExpiredTokenCount--;
                token += "|expired";
            }

            var anonymous = FakeAuthAccount.IsAnonymous;
            return new ProviderCredential(userId, token, anonymous, anonymous ? "Guest" : userId);
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            s_latest = null;
            ProviderRegistry.Register(AuthCategory.Id, Id, context => new FakeAuthProvider(context));
        }
    }
}
