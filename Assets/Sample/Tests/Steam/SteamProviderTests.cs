using System;
using System.Collections;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Achievements.Steam;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.Auth.Steam;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.CloudSave.SteamCloud;
using Frenil.PlatformServices.Vendors.Steamworks;
using NUnit.Framework;
using Steamworks;
using UnityEngine;
using UnityEngine.TestTools;

namespace PlatformServices.Sample.Tests.Steam
{
    /// <summary>
    /// 실제 Steam 클라이언트와 테스트 앱 480으로 Steam 제공사 세 개를 확인한다(M3).
    /// Steam이 꺼져 있으면 건너뛴다. 업적 테스트는 지금 Steam 계정의 Spacewar 업적을 바꾸고 끝에 되돌린다.
    /// </summary>
    [Category("Steam")]
    public sealed class SteamProviderTests
    {
        private const string Spacewar = "ACH_WIN_ONE_GAME";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (!SteamAPI.IsSteamRunning()) Assert.Ignore("Steam 클라이언트가 실행 중이 아니다");
            var init = SteamworksVendor.Initialize(SteamworksVendor.TestAppId, "test");
            Assert.IsTrue(init.IsSuccess, init.ToString());
            yield break;
        }

        [UnityTest]
        public IEnumerator Auth_IssuesTicket_SteamAcceptsIt_AndRejectsEmptyUser() => Run(async () =>
        {
            var provider = new SteamAuthProvider(new ProviderContext(AuthCategory.Id, SteamAuthProvider.Id, null, null));
            Assert.IsTrue((await provider.InitializeAsync()).IsSuccess);

            var signIn = await provider.SignInAsync(true);
            Assert.IsTrue(signIn.IsSuccess, signIn.ToString());
            var credential = signIn.Value;
            Assert.AreEqual(SteamUser.GetSteamID().m_SteamID.ToString(), credential.ProviderUserId);
            Assert.IsFalse(string.IsNullOrEmpty(credential.Token));
            Debug.Log($"[SteamTest] user {credential.ProviderUserId} ({credential.DisplayName}), ticket {credential.Token.Length / 2} bytes");

            var inner = new AcceptBackend();
            var backend = new SteamTicketCheckBackend(inner);
            var verified = await backend.VerifyLoginAsync(new AuthVerifyRequest(SteamAuthProvider.Id, credential.ProviderUserId, credential.Token));
            Debug.Log($"[SteamTest] ticket check: {backend.LastCheck}");
            Assert.IsTrue(verified.IsSuccess, verified.ToString());
            Assert.AreEqual(1, inner.Calls);

            // SteamID가 없는 요청은 Steam에 묻기 전에 거절한다. 실제 계정 ID를 코드에 두지 않으려고 다른 사용자 대신 빈 값을 쓴다.
            var rejected = await backend.VerifyLoginAsync(new AuthVerifyRequest(SteamAuthProvider.Id, string.Empty, credential.Token));
            Debug.Log($"[SteamTest] empty user check: {backend.LastCheck}");
            Assert.IsFalse(rejected.IsSuccess);
            Assert.AreEqual(ErrorKind.Backend, rejected.Error.Kind);
            Assert.AreEqual(1, inner.Calls, "거절한 요청은 안쪽 서버로 가지 않는다");

            Assert.IsTrue((await provider.SignOutAsync()).IsSuccess);
        });

        [UnityTest]
        public IEnumerator CloudSave_WriteReadDelete() => Run(async () =>
        {
            var provider = new SteamCloudSaveProvider(new ProviderContext(CloudSaveCategory.Id, SteamCloudSaveProvider.Id, null, null));
            Assert.IsTrue((await provider.InitializeAsync()).IsSuccess);

            const string player = "steam-test";
            var slot = "slot-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var text = "{\"hello\":\"스팀\",\"at\":\"" + DateTime.UtcNow.ToString("o") + "\"}";

            Assert.IsTrue((await provider.WriteAsync(player, slot, text)).IsSuccess);
            var read = await provider.ReadAsync(player, slot);
            Assert.IsTrue(read.IsSuccess, read.ToString());
            Assert.AreEqual(text, read.Value);
            Debug.Log($"[SteamTest] cloud file {SteamCloudSaveProvider.FileName(player, slot)}, cloud enabled {SteamCloudSaveProvider.IsCloudEnabled}");

            Assert.IsTrue((await provider.DeleteAsync(player, slot)).IsSuccess);
            var gone = await provider.ReadAsync(player, slot);
            Assert.IsTrue(gone.IsSuccess);
            Assert.IsNull(gone.Value);
        });

        [UnityTest]
        public IEnumerator Achievements_UnlockFetchReset() => Run(async () =>
        {
            var provider = new SteamAchievementProvider(new ProviderContext(AchievementsCategory.Id, SteamAchievementProvider.Id, null, null));
            Assert.IsTrue((await provider.InitializeAsync()).IsSuccess);

            var before = await provider.FetchAsync();
            Assert.IsTrue(before.IsSuccess, before.ToString());
            Debug.Log($"[SteamTest] Spacewar achievements: {before.Value.Count}");
            Assert.IsTrue(Contains(before.Value, Spacewar, out _), "480에 ACH_WIN_ONE_GAME 이 있어야 한다");

            try
            {
                Assert.IsTrue((await provider.SetProgressAsync(Spacewar, 0, 1)).IsSuccess, "진행도만은 Steam에 보내지 않는다");
                var unlock = await provider.SetProgressAsync(Spacewar, 1, 1);
                Assert.IsTrue(unlock.IsSuccess, unlock.ToString());

                var after = await provider.FetchAsync();
                Assert.IsTrue(Contains(after.Value, Spacewar, out var unlocked) && unlocked);

                var unknown = await provider.SetProgressAsync("NOT_A_SPACEWAR_ACHIEVEMENT", 1, 1);
                Assert.AreEqual("STEAM_UNKNOWN_ACHIEVEMENT", unknown.Error?.SdkCode);
            }
            finally
            {
                var reset = await provider.ResetAllAsync();
                Assert.IsTrue(reset.IsSuccess, reset.ToString());
            }

            var cleared = await provider.FetchAsync();
            Assert.IsTrue(Contains(cleared.Value, Spacewar, out var still) && !still);
        });

        [Test]
        public void Overlay_PausesAppLifecycle()
        {
            var before = AppLifecycle.IsPaused;
            SteamworksVendor.SimulateOverlay(true);
            Assert.IsTrue(AppLifecycle.IsPaused);
            Assert.IsTrue(SteamworksVendor.IsOverlayActive);
            SteamworksVendor.SimulateOverlay(false);
            Assert.AreEqual(before, AppLifecycle.IsPaused);
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<PlatformAchievement> list, string id, out bool unlocked)
        {
            foreach (var item in list)
            {
                if (item.PlatformId != id) continue;
                unlocked = item.Unlocked;
                return true;
            }

            unlocked = false;
            return false;
        }

        private static IEnumerator Run(Func<Awaitable> body)
        {
            var task = body();
            var awaiter = task.GetAwaiter();
            var end = Time.realtimeSinceStartup + 30f;
            while (!awaiter.IsCompleted)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail("30초 안에 끝나지 않았다");
                yield return null;
            }

            awaiter.GetResult();
        }

        private sealed class AcceptBackend : IAuthBackend
        {
            public int Calls { get; private set; }

            public Awaitable<Result<AuthVerification>> VerifyLoginAsync(AuthVerifyRequest request)
            {
                Calls++;
                return AwaitableUtil.Completed(Result<AuthVerification>.Ok(new AuthVerification("player-steam", "session", 3600f, Calls == 1)));
            }
        }
    }
}
