using System;
using NUnit.Framework;

namespace Frenil.PlatformServices.Auth.Tests
{
    public sealed class AuthSessionTests
    {
        private static readonly long Now = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc).Ticks;

        private static AuthSession Session(string providerUserId = "uid-1", long? expires = null) =>
            new AuthSession("player-1", "fake", providerUserId, "session\twith\ttabs\nand lines", Now, expires ?? Now + TimeSpan.TicksPerDay);

        [Test]
        public void Serialize_RoundTrips_SpecialCharacters()
        {
            var restored = AuthSession.Deserialize(Session().Serialize());

            Assert.AreEqual("player-1", restored.PlayerId);
            Assert.AreEqual("fake", restored.ProviderId);
            Assert.AreEqual("uid-1", restored.ProviderUserId);
            Assert.AreEqual("session\twith\ttabs\nand lines", restored.SessionToken);
            Assert.AreEqual(Now, restored.VerifiedAtTicks);
            Assert.AreEqual(Now + TimeSpan.TicksPerDay, restored.ExpiresAtTicks);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("garbage")]
        [TestCase("auth-session v1\nnot\tbase64!\t\t\t1\t2")]
        [TestCase("auth-session v1\nAAAA\tAAAA")]
        [TestCase("auth-signed-out v1")]
        public void Deserialize_Broken_ReturnsNull(string text)
        {
            Assert.IsNull(AuthSession.Deserialize(text));
        }

        [Test]
        public void Policy_None_WhenNoSession()
        {
            Assert.AreEqual(SessionCheck.None, SessionPolicy.Check(null, "fake", "uid-1", Now));
        }

        [Test]
        public void Policy_Usable_SameAccountBeforeExpiry()
        {
            Assert.AreEqual(SessionCheck.Usable, SessionPolicy.Check(Session(), "fake", "uid-1", Now + 1));
        }

        [Test]
        public void Policy_Expired_AtOrAfterExpiry()
        {
            var session = Session(expires: Now + 10);
            Assert.AreEqual(SessionCheck.Expired, SessionPolicy.Check(session, "fake", "uid-1", Now + 10));
        }

        [Test]
        public void Policy_DifferentAccount_OtherUserOrProvider()
        {
            Assert.AreEqual(SessionCheck.DifferentAccount, SessionPolicy.Check(Session(), "fake", "uid-2", Now));
            Assert.AreEqual(SessionCheck.DifferentAccount, SessionPolicy.Check(Session(), "steam", "uid-1", Now));
        }
    }
}
