using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class AboutInfoTests
    {
        [Fact]
        public void Version_is_the_assembly_version_without_a_build_suffix()
        {
            Assert.Equal("1.3.0", AboutInfo.Version);
        }

        [Fact]
        public void Text_names_the_app_version_author_and_licence()
        {
            var text = AboutInfo.Text;
            Assert.Contains("WV2 Overlay", text);
            Assert.Contains("1.3.0", text);
            Assert.Contains("Zulhardy", text);
            Assert.Contains("MIT", text);
        }
    }
}
