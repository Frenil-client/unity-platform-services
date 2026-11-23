using System;
using NUnit.Framework;

namespace Frenil.PlatformServices.CloudSave.Tests
{
    /// <summary>저장 봉투, 충돌 규칙, 형식 변환 (SPEC 6.5). 엔진 없이 도는 순수 로직.</summary>
    public sealed class CloudSaveCoreTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 23, 8, 0, 0, DateTimeKind.Utc);

        private static SaveEnvelope E(long revision, string payload, int format = 1) => new SaveEnvelope(format, revision, T0, "dev", "player-1", payload);

        [Test]
        public void Envelope_RoundTrip()
        {
            var original = new SaveEnvelope(3, 12, T0, "pc-1", "player-1", "{\"gems\":30,\"name\":\"한글\"}\nline2");
            var copy = SaveEnvelope.Deserialize(original.Serialize());

            Assert.AreEqual(3, copy.FormatVersion);
            Assert.AreEqual(12, copy.Revision);
            Assert.AreEqual(T0, copy.SavedAtUtc);
            Assert.AreEqual("pc-1", copy.DeviceId);
            Assert.AreEqual("player-1", copy.PlayerId);
            Assert.AreEqual(original.Payload, copy.Payload);
            Assert.IsTrue(copy.IsIntact);
            Assert.IsTrue(copy.SameContent(original));
        }

        [Test]
        public void Envelope_TamperedPayload_NotIntact()
        {
            var text = E(1, "gems=30").Serialize();
            var lines = text.Split('\n');
            lines[7] = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("gems=99999"));
            Assert.IsFalse(SaveEnvelope.Deserialize(string.Join("\n", lines)).IsIntact);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not a save")]
        [TestCase("cloudsave v1\nformat:x\nrevision:1\nsaved:0\ndevice:\nplayer:\nchecksum:0\n")]
        [TestCase("cloudsave v1\nformat:1")]
        public void Envelope_Garbage_IsNull(string text)
        {
            Assert.IsNull(SaveEnvelope.Deserialize(text));
        }

        [Test]
        public void Envelope_ToleratesCrLf()
        {
            var text = E(4, "a").Serialize().Replace("\n", "\r\n");
            Assert.AreEqual(4, SaveEnvelope.Deserialize(text).Revision);
        }

        [Test]
        public void Conflict_Matrix()
        {
            Assert.AreEqual(SaveDecision.Nothing, SaveConflictRule.Decide(null, null));
            Assert.AreEqual(SaveDecision.UseLocal, SaveConflictRule.Decide(E(1, "a"), null));
            Assert.AreEqual(SaveDecision.UseCloud, SaveConflictRule.Decide(null, E(1, "a")));
            Assert.AreEqual(SaveDecision.UseLocal, SaveConflictRule.Decide(E(3, "a"), E(2, "b")));
            Assert.AreEqual(SaveDecision.UseCloud, SaveConflictRule.Decide(E(2, "a"), E(3, "b")));
            Assert.AreEqual(SaveDecision.Same, SaveConflictRule.Decide(E(2, "a"), E(2, "a")));
            Assert.AreEqual(SaveDecision.AskUser, SaveConflictRule.Decide(E(2, "a"), E(2, "b")));
        }

        [Test]
        public void NextRevision_IsHighestKnownPlusOne()
        {
            Assert.AreEqual(1, SaveConflictRule.NextRevision(null, null));
            Assert.AreEqual(6, SaveConflictRule.NextRevision(E(5, "a"), E(2, "b")));
            Assert.AreEqual(8, SaveConflictRule.NextRevision(E(5, "a"), E(7, "b")));
        }

        [Test]
        public void Migration_Chain()
        {
            var format = new SaveFormat(3)
                .AddMigration(1, s => s + "|v2")
                .AddMigration(2, s => s + "|v3");

            var result = format.Migrate(1, "v1");
            Assert.IsTrue(result.IsOk);
            Assert.AreEqual("v1|v2|v3", result.Payload);
            Assert.AreEqual(2, result.Steps);

            Assert.AreEqual(0, format.Migrate(3, "x").Steps);
        }

        [Test]
        public void Migration_Future_Missing_Failed()
        {
            var format = new SaveFormat(3).AddMigration(2, _ => throw new InvalidOperationException("bad data"));

            Assert.AreEqual(MigrationStatus.FutureFormat, format.Migrate(4, "x").Status);
            Assert.AreEqual(MigrationStatus.MissingStep, format.Migrate(1, "x").Status);
            var failed = format.Migrate(2, "x");
            Assert.AreEqual(MigrationStatus.Failed, failed.Status);
            StringAssert.Contains("bad data", failed.Message);
        }
    }
}
