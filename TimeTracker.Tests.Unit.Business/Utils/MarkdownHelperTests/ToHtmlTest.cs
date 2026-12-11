using TimeTracker.Business.Common.Helpers;
using TimeTracker.Tests.Unit.Business.Core;

namespace TimeTracker.Tests.Unit.Business.Utils.MarkdownHelperTests;

public class ToHtmlTest : BaseUnitTest
{
    [Fact]
    public void ShouldPreserveSingleLineBreakWhenRequested()
    {
        var html = MarkdownHelper.ToHtml("First line\nSecond line", isPreserveLineBreaks: true);

        Assert.Contains("First line<br />\nSecond line", html);
    }

    [Fact]
    public void ShouldUseStandardMarkdownLineBreaksByDefault()
    {
        var html = MarkdownHelper.ToHtml("First line\nSecond line");

        Assert.DoesNotContain("<br", html);
    }

    [Fact]
    public void ShouldRenderJsonCodeBlockWithLongArrayStringsWithoutHanging()
    {
        const string markdown = """
            ```json
            {
              "escaped": "quote \" and \\ backslash",
              "sameAs": [
                "[https://github.com/PassKee-org](https://github.com/PassKee-org)",
                "[https://discord.gg/xxJD3f9yA](https://discord.gg/xxJD3f9yA)"
              ],
              "count": 42,
              "active": true
            }
            ```
            """;

        var html = MarkdownHelper.ToHtml(markdown, isPreserveLineBreaks: true);

        Assert.Contains("class=\"json\"", html);
        Assert.Contains("class=\"jsonKey\"", html);
        Assert.Contains("class=\"jsonString\"", html);
        Assert.Contains("class=\"jsonNumber\"", html);
        Assert.Contains("class=\"jsonConst\"", html);
    }

    [Fact]
    public void ShouldRenderJsonCodeBlockWithUnclosedLongStringWithoutHanging()
    {
        var markdown = "```json\n{\n  \"unclosed\": \"" + new string('x', 200) + "\n}\n```";

        var html = MarkdownHelper.ToHtml(markdown, isPreserveLineBreaks: true);

        Assert.Contains("class=\"json\"", html);
    }
}
