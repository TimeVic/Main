using ColorCode;
using ColorCode.Common;

namespace TimeTracker.Business.Common.Helpers.Markdown;

/// <summary>
/// Overrides ColorCode's built-in JSON language rules whose nested quantifiers
/// (<c>[^"\\]*(?:\\[^\r\n]|[^"\\]*)*</c>) cause exponential catastrophic backtracking (ReDoS)
/// on multi-element JSON string arrays and unclosed long strings.
/// </summary>
internal sealed class SafeJsonLanguage : ILanguage
{
    public string Id => LanguageId.Json;

    public string? FirstLinePattern => null;

    public string Name => "JSON";

    public string CssClassName => "json";

    public IList<LanguageRule> Rules { get; } =
    [
        new LanguageRule(
            @"[,\{]\s*(""(?:\\[^\r\n]|[^""\\])*"")\s*:",
            new Dictionary<int, string> { { 1, ScopeName.JsonKey } }
        ),
        new LanguageRule(
            @"""(?:\\[^\r\n]|[^""\\])*""",
            new Dictionary<int, string> { { 0, ScopeName.JsonString } }
        ),
        new LanguageRule(
            @"-?(?:0|[1-9][0-9]*)(?:\.[0-9]*)?(?:[eE][-+]?[0-9]+)?",
            new Dictionary<int, string> { { 0, ScopeName.JsonNumber } }
        ),
        new LanguageRule(
            @"\b(true|false|null)\b",
            new Dictionary<int, string> { { 1, ScopeName.JsonConst } }
        )
    ];

    public bool HasAlias(string lang) => false;
}
