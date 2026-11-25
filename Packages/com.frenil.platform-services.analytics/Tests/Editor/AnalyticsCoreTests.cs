using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Frenil.PlatformServices.Analytics.Tests
{
    /// <summary>스키마 검사, 매핑과 이름 규칙, 수집 동의 (SPEC 5.6, 6.2). 엔진 없이 도는 순수 로직.</summary>
    public sealed class AnalyticsCoreTests
    {
        private static AnalyticsSchema Schema() => new AnalyticsSchema()
            .Define("stage_cleared",
                new ParamDefinition("stage", ParamType.Int, true),
                new ParamDefinition("time", ParamType.Float),
                new ParamDefinition("mode", ParamType.String),
                new ParamDefinition("first", ParamType.Bool));

        private static Dictionary<string, object> P(params (string key, object value)[] items) =>
            items.ToDictionary(i => i.key, i => i.value);

        // ---------------------------------------------------------------- 스키마

        [Test]
        public void Validate_Ok()
        {
            Assert.IsEmpty(Schema().Validate("stage_cleared", P(("stage", 3), ("time", 12.5f), ("mode", "hard"), ("first", true))));
        }

        [Test]
        public void Validate_UnknownEvent()
        {
            var issues = Schema().Validate("stage_clear", null);
            Assert.AreEqual(SchemaIssueKind.UnknownEvent, issues.Single().Kind);
        }

        [Test]
        public void Validate_MissingRequired()
        {
            var issues = Schema().Validate("stage_cleared", P(("time", 1f)));
            Assert.AreEqual(SchemaIssueKind.MissingParam, issues.Single().Kind);
            StringAssert.Contains("stage", issues[0].Detail);
        }

        [Test]
        public void Validate_WrongType()
        {
            var issues = Schema().Validate("stage_cleared", P(("stage", "3")));
            Assert.AreEqual(SchemaIssueKind.WrongType, issues.Single().Kind);
        }

        [Test]
        public void Validate_FloatAcceptsIntegers_IntRejectsFloat()
        {
            Assert.IsEmpty(Schema().Validate("stage_cleared", P(("stage", 1), ("time", 3))));
            Assert.AreEqual(SchemaIssueKind.WrongType, Schema().Validate("stage_cleared", P(("stage", 1.5f))).Single().Kind);
        }

        [Test]
        public void Validate_UnknownParam()
        {
            var issues = Schema().Validate("stage_cleared", P(("stage", 1), ("score", 10)));
            Assert.AreEqual(SchemaIssueKind.UnknownParam, issues.Single().Kind);
        }

        [Test]
        public void PlatformEvents_AreDefined()
        {
            var schema = new AnalyticsSchema().AddPlatformEvents();
            Assert.IsTrue(schema.Contains("login"));
            Assert.IsTrue(schema.Contains("ad_reward_granted"));
            Assert.IsTrue(schema.Contains("purchase_completed"));
            Assert.IsEmpty(schema.Validate("purchase_completed", P(("product_id", "gem_100"), ("provider", "fake"), ("recovered", false))));
        }

        // ---------------------------------------------------------------- 매핑과 이름 규칙

        [Test]
        public void Mapping_Identity_And_Except()
        {
            Assert.IsTrue(EventMapping.Identity().TryResolve("stage_cleared", out var same));
            Assert.AreEqual("stage_cleared", same);
            Assert.IsFalse(EventMapping.IdentityExcept(new[] { "stage_cleared" }).TryResolve("stage_cleared", out _));
        }

        [Test]
        public void Mapping_Table_TokenLookup()
        {
            var adjust = EventMapping.Table().Map("purchase_completed", "abc123");
            Assert.IsTrue(adjust.TryResolve("purchase_completed", out var token));
            Assert.AreEqual("abc123", token);
            Assert.IsFalse(adjust.TryResolve("login", out _));
        }

        [Test]
        public void MappingCheck_FindsMissing()
        {
            var schema = new AnalyticsSchema().AddPlatformEvents();
            var issues = MappingCheck.Check(schema, EventMapping.Table().Map("login", "t1"));
            CollectionAssert.AreEquivalent(new[] { "ad_reward_granted", "purchase_completed", "achievement_unlocked", "content_downloaded" },
                issues.Where(i => i.Kind == SchemaIssueKind.MissingMapping).Select(i => i.EventName));
        }

        [TestCase("stage_cleared", true)]
        [TestCase("Stage1", true)]
        [TestCase("1stage", false)]
        [TestCase("stage-cleared", false)]
        [TestCase("firebase_login", false)]
        [TestCase("ga_session", false)]
        [TestCase("google_x", false)]
        [TestCase("a_very_long_event_name_that_goes_beyond_40", false)]
        public void FirebaseRule(string name, bool ok)
        {
            Assert.AreEqual(ok, FirebaseNameRule.Instance.CheckEventName(name) == null, name);
        }

        [Test]
        public void MappingCheck_FirebaseRule_FlagsEventAndParamNames()
        {
            var schema = new AnalyticsSchema().Define("stage-cleared", new ParamDefinition("ga_score", ParamType.Int));
            var issues = MappingCheck.Check(schema, EventMapping.Identity(), FirebaseNameRule.Instance);
            Assert.AreEqual(2, issues.Count(i => i.Kind == SchemaIssueKind.InvalidName));
        }

        // ---------------------------------------------------------------- 동의

        [Test]
        public void Consent_UnknownAndDenied_Drop_GrantedPasses()
        {
            var gate = new ConsentGate();
            Assert.IsFalse(gate.TryPass());
            gate.Set(ConsentState.Denied);
            Assert.IsFalse(gate.TryPass());
            gate.Set(ConsentState.Granted);
            Assert.IsTrue(gate.TryPass());
            Assert.AreEqual(2, gate.DroppedCount);
        }

        [TestCase(ConsentState.Granted)]
        [TestCase(ConsentState.Denied)]
        [TestCase(ConsentState.Unknown)]
        public void Consent_RoundTrip(ConsentState state)
        {
            Assert.AreEqual(state, ConsentGate.Deserialize(ConsentGate.Serialize(state)));
        }

        [Test]
        public void Consent_GarbageIsUnknown()
        {
            Assert.AreEqual(ConsentState.Unknown, ConsentGate.Deserialize("yes please"));
            Assert.AreEqual(ConsentState.Unknown, ConsentGate.Deserialize(null));
        }
    }
}
