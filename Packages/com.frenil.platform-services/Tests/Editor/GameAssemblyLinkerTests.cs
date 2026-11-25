using System.Collections.Generic;
using Frenil.PlatformServices.Editor;
using NUnit.Framework;

namespace Frenil.PlatformServices.Tests
{
    /// <summary>게임 asmdef에 카테고리 참조를 넣는 글 편집. 있는 참조와 다른 항목은 그대로 둔다.</summary>
    public sealed class GameAssemblyLinkerTests
    {
        private static (string, string[])[] Wanted(params string[] names)
        {
            var list = new List<(string, string[])>();
            foreach (var name in names) list.Add((name, new[] { name, "GUID:" + name.GetHashCode().ToString("x") }));
            return list.ToArray();
        }

        [Test]
        public void AssembliesFor_CommonFirst_TestingOnlyWhenAsked()
        {
            CollectionAssert.AreEqual(
                new[] { "Frenil.PlatformServices.Core", "Frenil.PlatformServices", "Frenil.PlatformServices.Ads.Core", "Frenil.PlatformServices.Ads", "Frenil.PlatformServices.Content.Core", "Frenil.PlatformServices.Content" },
                GameAssemblyLinker.AssembliesFor(new[] { "ads", "content" }, false));
            CollectionAssert.Contains(GameAssemblyLinker.AssembliesFor(new[] { "ads" }, true), "Frenil.PlatformServices.Testing.Ads");
            CollectionAssert.DoesNotContain(GameAssemblyLinker.AssembliesFor(new[] { "analytics" }, true), "Frenil.PlatformServices.Testing.Analytics");
        }

        [Test]
        public void AddsOnlyMissing_KeepsOtherFields()
        {
            const string json = "{\n    \"name\": \"Game\",\n    \"references\": [\n        \"Frenil.PlatformServices\",\n        \"UnityEngine.UI\"\n    ],\n    \"autoReferenced\": true\n}";
            var added = new List<string>();
            var result = GameAssemblyLinker.AddReferences(json, Wanted("Frenil.PlatformServices.Core", "Frenil.PlatformServices"), added);

            CollectionAssert.AreEqual(new[] { "Frenil.PlatformServices.Core" }, added);
            StringAssert.Contains("\"UnityEngine.UI\"", result);
            StringAssert.Contains("\"name\": \"Game\"", result);
            StringAssert.Contains("\"autoReferenced\": true", result);
            Assert.AreEqual(1, Count(result, "\"Frenil.PlatformServices\""));
        }

        [Test]
        public void GuidReference_CountsAsPresent()
        {
            var wanted = new[] { ("Frenil.PlatformServices", new[] { "Frenil.PlatformServices", "GUID:abc" }) };
            const string json = "{ \"name\": \"Game\", \"references\": [ \"GUID:abc\" ] }";
            var added = new List<string>();
            Assert.AreEqual(json, GameAssemblyLinker.AddReferences(json, wanted, added));
            Assert.IsEmpty(added);
        }

        [Test]
        public void NoReferencesKey_Inserted()
        {
            var added = new List<string>();
            var result = GameAssemblyLinker.AddReferences("{\n    \"name\": \"Game\"\n}", Wanted("Frenil.PlatformServices"), added);
            StringAssert.Contains("\"references\": [\n        \"Frenil.PlatformServices\"\n    ],", result);
            StringAssert.Contains("\"name\": \"Game\"", result);
        }

        private static int Count(string text, string part)
        {
            var count = 0;
            for (var i = text.IndexOf(part); i >= 0; i = text.IndexOf(part, i + part.Length)) count++;
            return count;
        }
    }
}
