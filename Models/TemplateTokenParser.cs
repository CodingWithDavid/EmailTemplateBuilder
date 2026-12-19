using System.Text;
using System.Text.RegularExpressions;

namespace Tokens.Models;

public enum TemplateSegmentKind
{
    PlainText,
    ResolvedToken,
    UnknownToken
}

public sealed record TemplateSegment(
    TemplateSegmentKind Kind,
    string RawText,
    string DisplayText);

public static partial class TemplateTokenParser
{
    [GeneratedRegex(@"%%[^%\r\n]+%%")]
    private static partial Regex TokenPattern();

    public static IReadOnlyList<TemplateSegment> Parse(
        string? template,
        IReadOnlySet<string> allowedTokens,
        IReadOnlyDictionary<string, string> sampleValues)
    {
        if (string.IsNullOrEmpty(template))
        {
            return Array.Empty<TemplateSegment>();
        }

        var segments = new List<TemplateSegment>();
        var lastIndex = 0;

        foreach (Match match in TokenPattern().Matches(template))
        {
            if (match.Index > lastIndex)
            {
                var plain = template[lastIndex..match.Index];
                segments.Add(new TemplateSegment(TemplateSegmentKind.PlainText, plain, plain));
            }

            var rawToken = match.Value;
            if (allowedTokens.Contains(rawToken))
            {
                var resolved = sampleValues.TryGetValue(rawToken, out var value) && !string.IsNullOrWhiteSpace(value)
                    ? value
                    : rawToken;
                segments.Add(new TemplateSegment(TemplateSegmentKind.ResolvedToken, rawToken, resolved));
            }
            else
            {
                segments.Add(new TemplateSegment(TemplateSegmentKind.UnknownToken, rawToken, rawToken));
            }

            lastIndex = match.Index + match.Length;
        }

        if (lastIndex < template.Length)
        {
            var tail = template[lastIndex..];
            segments.Add(new TemplateSegment(TemplateSegmentKind.PlainText, tail, tail));
        }

        return segments;
    }

    public static IReadOnlyList<string> FindUnknownTokens(
        string? template,
        IReadOnlySet<string> allowedTokens)
    {
        if (string.IsNullOrEmpty(template))
        {
            return Array.Empty<string>();
        }

        return TokenPattern()
            .Matches(template)
            .Select(m => m.Value)
            .Where(token => !allowedTokens.Contains(token))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public static int CountTokens(string? template, IReadOnlySet<string> allowedTokens)
    {
        if (string.IsNullOrEmpty(template))
        {
            return 0;
        }

        return TokenPattern()
            .Matches(template)
            .Count(m => allowedTokens.Contains(m.Value));
    }

    public static string RenderPlainText(
        string? template,
        IReadOnlySet<string> allowedTokens,
        IReadOnlyDictionary<string, string> sampleValues)
    {
        var segments = Parse(template, allowedTokens, sampleValues);
        var builder = new StringBuilder();
        foreach (var segment in segments)
        {
            builder.Append(segment.DisplayText);
        }

        return builder.ToString();
    }
}
