using System;
using System.Threading.Tasks;
using Wv2Overlay.Updates;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class UpdateCheckerTests
    {
        [Theory]
        [InlineData("1.3.0", "v1.3.1", true)]
        [InlineData("1.3.0", "v1.4.0", true)]
        [InlineData("1.3.0", "2.0.0", true)]
        [InlineData("1.3.0", "v1.3.0", false)]
        [InlineData("1.3.0", "v1.2.1", false)]
        [InlineData("1.3.0", "v1.10.0", true)]      // numeric, not text, comparison
        [InlineData("1.3.0", "garbage", false)]
        [InlineData("1.3.0", "", false)]
        public void IsNewer_compares_versions_numerically(string current, string latest, bool expected)
            => Assert.Equal(expected, UpdateChecker.IsNewer(current, latest));

        [Fact]
        public void Parse_reads_tag_and_page_from_a_release()
        {
            var r = UpdateChecker.Parse("{\"tag_name\":\"v1.4.0\",\"html_url\":\"https://github.com/Zulhardy/wvp2-overlay/releases/tag/v1.4.0\",\"body\":\"x\"}");
            Assert.Equal("v1.4.0", r!.Tag);
            Assert.Equal("https://github.com/Zulhardy/wvp2-overlay/releases/tag/v1.4.0", r.Url);
        }

        [Theory]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("{\"message\":\"Not Found\"}")]
        public void Parse_returns_null_for_anything_that_is_not_a_release(string json)
            => Assert.Null(UpdateChecker.Parse(json));

        [Fact]
        public void Parse_ignores_a_release_page_that_is_not_on_github()
        {
            var r = UpdateChecker.Parse("{\"tag_name\":\"v9.0.0\",\"html_url\":\"https://evil.example/x\"}");
            Assert.Equal(UpdateChecker.ReleasesPage, r!.Url);
        }

        [Fact]
        public async Task Check_reports_an_available_update()
        {
            var s = await UpdateChecker.CheckAsync("1.3.0", () => Task.FromResult("{\"tag_name\":\"v1.4.0\",\"html_url\":\"https://github.com/Zulhardy/wvp2-overlay/releases/tag/v1.4.0\"}"));
            Assert.Equal(UpdateState.Available, s.State);
            Assert.Contains("1.4.0", s.Message);
            Assert.StartsWith("https://github.com/", s.Url);
        }

        [Fact]
        public async Task Check_reports_up_to_date()
        {
            var s = await UpdateChecker.CheckAsync("1.3.0", () => Task.FromResult("{\"tag_name\":\"v1.3.0\",\"html_url\":\"https://github.com/Zulhardy/wvp2-overlay/releases/tag/v1.3.0\"}"));
            Assert.Equal(UpdateState.UpToDate, s.State);
        }

        [Fact]
        public async Task Check_reports_failure_when_offline_or_unreadable_and_never_throws()
        {
            var offline = await UpdateChecker.CheckAsync("1.3.0", () => throw new System.Net.Http.HttpRequestException("no network"));
            Assert.Equal(UpdateState.Failed, offline.State);
            var junk = await UpdateChecker.CheckAsync("1.3.0", () => Task.FromResult("<html>"));
            Assert.Equal(UpdateState.Failed, junk.State);
        }
    }
}
