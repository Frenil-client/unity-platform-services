using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>
    /// 게임 asmdef에 고른 카테고리가 쓰는 어셈블리 참조를 넣는다. asmdef 참조는 이어지지 않아 게임 코드가 쓰는 타입의 어셈블리를 모두 적어야 해서다.
    /// 이미 있는 참조와 다른 항목은 건드리지 않고, 없는 참조만 뒤에 붙인다. asmdef를 쓰지 않는 게임(Assembly-CSharp)은 필요 없다.
    /// </summary>
    public static class GameAssemblyLinker
    {
        public const string CommonCore = "Frenil.PlatformServices.Core";
        public const string Common = "Frenil.PlatformServices";

        /// <summary>카테고리의 가짜 서버(testing). 적용 확인용이라 고를 때만 넣는다.</summary>
        public static readonly IReadOnlyDictionary<string, string> TestingAssemblies = new Dictionary<string, string>
        {
            { "auth", "Frenil.PlatformServices.Testing.Auth" },
            { "ads", "Frenil.PlatformServices.Testing.Ads" },
            { "purchase", "Frenil.PlatformServices.Testing.Purchase" },
        };

        private static readonly Regex s_references = new Regex("\"references\"\\s*:\\s*\\[(?<items>[^\\]]*)\\]", RegexOptions.Singleline);
        private static readonly Regex s_item = new Regex("\"(?<value>[^\"]*)\"");

        /// <summary>고른 카테고리에 필요한 어셈블리 이름. 공통 두 개가 먼저다.</summary>
        public static List<string> AssembliesFor(IEnumerable<string> categoryIds, bool includeTesting)
        {
            var names = new List<string> { CommonCore, Common };
            foreach (var id in categoryIds)
            {
                var info = CategoryInfo.Find(id);
                if (info == null) continue;
                names.AddRange(info.GameAssemblies);
                if (includeTesting && TestingAssemblies.TryGetValue(id, out var testing)) names.Add(testing);
            }

            return names;
        }

        /// <summary>
        /// asmdef 글에서 references 배열에 없는 항목만 붙인다. 있는지는 이름 또는 "GUID:..." 둘 다로 본다(alternates).
        /// 글의 다른 부분은 그대로 둔다. 바꾼 글을 돌려주고 붙인 항목을 added에 담는다.
        /// </summary>
        public static string AddReferences(string json, IReadOnlyList<(string write, string[] alternates)> wanted, List<string> added)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));

            var existing = new List<string>();
            var match = s_references.Match(json);
            if (match.Success)
            {
                foreach (Match item in s_item.Matches(match.Groups["items"].Value)) existing.Add(item.Groups["value"].Value);
            }

            var result = new List<string>(existing);
            foreach (var (write, alternates) in wanted)
            {
                var present = existing.Contains(write) || result.Contains(write);
                if (!present && alternates != null)
                {
                    foreach (var alternate in alternates)
                    {
                        if (existing.Contains(alternate)) present = true;
                    }
                }

                if (present) continue;
                result.Add(write);
                added?.Add(write);
            }

            if (added != null && added.Count == 0 && match.Success) return json;

            var array = new StringBuilder("\"references\": [");
            for (var i = 0; i < result.Count; i++)
            {
                array.Append(i == 0 ? "\n" : ",\n").Append("        \"").Append(result[i]).Append('"');
            }

            array.Append(result.Count > 0 ? "\n    ]" : "]");

            if (match.Success) return json.Substring(0, match.Index) + array + json.Substring(match.Index + match.Length);

            // references가 없으면 첫 중괄호 뒤(이름 앞)에 넣는다.
            var brace = json.IndexOf('{');
            if (brace < 0) throw new FormatException("asmdef 글이 아니다.");
            return json.Substring(0, brace + 1) + "\n    " + array + "," + json.Substring(brace + 1);
        }

        /// <summary>asmdef 에셋에 참조를 넣고 다시 가져온다. 붙인 어셈블리 이름 목록을 돌려준다.</summary>
        public static List<string> Link(AssemblyDefinitionAsset asset, IEnumerable<string> categoryIds, bool includeTesting)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("asmdef 에셋이 아니다.", nameof(asset));

            var json = File.ReadAllText(path);
            var useGuids = json.Contains("\"GUID:");
            var wanted = new List<(string, string[])>();
            var names = new List<string>();
            foreach (var name in AssembliesFor(categoryIds, includeTesting))
            {
                // 설치되지 않은 어셈블리는 넣지 않는다(카테고리 패키지가 없거나 testing이 없음).
                var asmdefPath = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(name);
                if (string.IsNullOrEmpty(asmdefPath)) continue;
                var guid = "GUID:" + AssetDatabase.AssetPathToGUID(asmdefPath);
                wanted.Add((useGuids ? guid : name, new[] { name, guid }));
                names.Add(name);
            }

            var added = new List<string>();
            var updated = AddReferences(json, wanted, added);
            if (added.Count == 0) return added;

            File.WriteAllText(path, updated, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path);
            return added;
        }
    }
}
