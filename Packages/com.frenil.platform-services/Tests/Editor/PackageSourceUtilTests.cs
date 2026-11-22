using Frenil.PlatformServices.Editor;
using NUnit.Framework;

namespace Frenil.PlatformServices.Tests
{
    public sealed class PackageSourceUtilTests
    {
        private const string Core = "com.frenil.platform-services";
        private const string Ads = "com.frenil.platform-services.ads";
        private const string Repo = "https://github.com/Frenil-client/unity-platform-services.git";

        [Test]
        public void Git_KeepsRepoAndTag_ChangesPath()
        {
            var id = PackageSourceUtil.BuildSiblingInstallId(Core, Repo + "?path=Packages/" + Core + "#v0.1.0", Ads);

            Assert.AreEqual(Repo + "?path=Packages/" + Ads + "#v0.1.0", id);
        }

        [Test]
        public void Git_WithoutTag()
        {
            var id = PackageSourceUtil.BuildSiblingInstallId(Core, Repo + "?path=Packages/" + Core, Ads);

            Assert.AreEqual(Repo + "?path=Packages/" + Ads, id);
        }

        [Test]
        public void Git_WithoutPath_ReturnsNull()
        {
            Assert.IsNull(PackageSourceUtil.BuildSiblingInstallId(Core, Repo + "#v0.1.0", Ads));
        }

        [Test]
        public void Git_PathOfOtherPackage_ReturnsNull()
        {
            // 경로 끝이 공통 패키지 이름과 정확히 같은 세그먼트여야 한다.
            Assert.IsNull(PackageSourceUtil.BuildSiblingInstallId(Core, Repo + "?path=Packages/x" + Core + "#v1", Ads));
        }

        [Test]
        public void LocalFolder_ReplacesLastSegment()
        {
            var id = PackageSourceUtil.BuildSiblingInstallId(Core, "file:C:/work/repo/Packages/" + Core, Ads);

            Assert.AreEqual("file:C:/work/repo/Packages/" + Ads, id);
        }

        [Test]
        public void Registry_ReturnsNull()
        {
            Assert.IsNull(PackageSourceUtil.BuildSiblingInstallId(Core, "0.1.0", Ads));
        }

        [Test]
        public void GitHubFileUrl_UsesTag()
        {
            var url = PackageSourceUtil.BuildGitHubFileUrl(Core, Repo + "?path=Packages/" + Core + "#v0.1.0", Ads,
                "Documentation~/providers/admob.md");

            Assert.AreEqual(
                "https://github.com/Frenil-client/unity-platform-services/blob/v0.1.0/Packages/" + Ads +
                "/Documentation~/providers/admob.md",
                url);
        }

        [Test]
        public void GitHubFileUrl_NoTag_UsesHead()
        {
            var url = PackageSourceUtil.BuildGitHubFileUrl(Core, Repo + "?path=Packages/" + Core, Ads, "README.md");

            StringAssert.Contains("/blob/HEAD/Packages/" + Ads + "/README.md", url);
        }

        [Test]
        public void GitHubFileUrl_NotGitHub_ReturnsNull()
        {
            Assert.IsNull(PackageSourceUtil.BuildGitHubFileUrl(Core, "https://gitlab.com/a/b.git?path=" + Core, Ads, "x.md"));
            Assert.IsNull(PackageSourceUtil.BuildGitHubFileUrl(Core, "file:C:/x/" + Core, Ads, "x.md"));
        }
    }
}
