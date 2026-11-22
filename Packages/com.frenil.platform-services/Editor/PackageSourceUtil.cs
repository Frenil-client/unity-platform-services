using System;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>
    /// 공통 패키지가 설치된 출처(Git URL, 로컬 폴더)에서 같은 저장소, 같은 태그의 카테고리 패키지 주소를 만든다.
    /// 그래서 설정 창으로 설치한 카테고리 패키지는 공통 패키지와 버전이 어긋나지 않는다.
    /// </summary>
    internal static class PackageSourceUtil
    {
        /// <summary>
        /// Client.Add에 넘길 형제 패키지 주소. 만들 수 없으면 null.
        /// </summary>
        /// <param name="coreSource">공통 패키지 packageId의 '@' 뒤 부분.</param>
        public static string BuildSiblingInstallId(string corePackageName, string coreSource, string targetPackageName)
        {
            if (string.IsNullOrEmpty(coreSource) || string.IsNullOrEmpty(corePackageName)) return null;

            if (coreSource.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
            {
                var path = coreSource.Substring("file:".Length).TrimEnd('/', '\\');
                if (!EndsWithSegment(path, corePackageName)) return null;
                return "file:" + path.Substring(0, path.Length - corePackageName.Length) + targetPackageName;
            }

            if (IsGit(coreSource))
            {
                SplitGit(coreSource, out var repo, out var pathValue, out var fragment);
                if (pathValue == null || !EndsWithSegment(pathValue, corePackageName)) return null;

                var newPath = pathValue.Substring(0, pathValue.Length - corePackageName.Length) + targetPackageName;
                return repo + "?path=" + newPath + (fragment == null ? string.Empty : "#" + fragment);
            }

            return null;
        }

        /// <summary>
        /// GitHub에서 패키지 안의 파일을 여는 주소. GitHub Git URL이 아니면 null.
        /// 태그가 없으면 기본 브랜치(HEAD)를 가리킨다.
        /// </summary>
        public static string BuildGitHubFileUrl(string corePackageName, string coreSource, string packageName, string relativePath)
        {
            if (string.IsNullOrEmpty(coreSource) || !IsGit(coreSource)) return null;

            SplitGit(coreSource, out var repo, out var pathValue, out var fragment);
            const string host = "https://github.com/";
            if (!repo.StartsWith(host, StringComparison.OrdinalIgnoreCase)) return null;
            if (pathValue == null || !EndsWithSegment(pathValue, corePackageName)) return null;

            var repoUrl = repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase) ? repo.Substring(0, repo.Length - 4) : repo;
            var packagesDir = pathValue.Substring(0, pathValue.Length - corePackageName.Length).Trim('/');
            var reference = string.IsNullOrEmpty(fragment) ? "HEAD" : fragment;

            var path = string.IsNullOrEmpty(packagesDir) ? packageName : packagesDir + "/" + packageName;
            return repoUrl + "/blob/" + reference + "/" + path + "/" + relativePath.TrimStart('/');
        }

        private static bool IsGit(string source)
        {
            return source.StartsWith("git", StringComparison.OrdinalIgnoreCase)
                   || source.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                   || source.StartsWith("ssh://", StringComparison.OrdinalIgnoreCase);
        }

        private static void SplitGit(string source, out string repo, out string pathValue, out string fragment)
        {
            fragment = null;
            var hash = source.IndexOf('#');
            if (hash >= 0)
            {
                fragment = source.Substring(hash + 1);
                source = source.Substring(0, hash);
            }

            pathValue = null;
            var query = source.IndexOf('?');
            if (query >= 0)
            {
                foreach (var pair in source.Substring(query + 1).Split('&'))
                {
                    if (pair.StartsWith("path=", StringComparison.Ordinal)) pathValue = pair.Substring("path=".Length).TrimEnd('/');
                }

                source = source.Substring(0, query);
            }

            repo = source;
        }

        private static bool EndsWithSegment(string path, string segment)
        {
            if (!path.EndsWith(segment, StringComparison.Ordinal)) return false;
            if (path.Length == segment.Length) return true;
            var before = path[path.Length - segment.Length - 1];
            return before == '/' || before == '\\';
        }
    }
}
