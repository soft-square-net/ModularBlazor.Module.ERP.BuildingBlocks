using System.Globalization;
using System.Text.RegularExpressions;

namespace ModularBlazor.Module.ERP.BuildingBlocks;

/// <summary>
/// What one gap-free counter belongs to. A module keeps a row per key and, in the transaction that posts the document,
/// locks it (or guards the last number with a concurrency token and retries), adds one and formats it. Drafts take no
/// number, and database sequences are not used: they leave gaps when a transaction fails.
/// </summary>
public sealed record DocumentNumberKey(string CompanyCode, string DocumentType, int Year);

/// <summary>
/// How a number looks: text with <c>{yyyy}</c>, <c>{yy}</c>, <c>{mm}</c> and exactly one <c>{n}</c>, which
/// <c>{n:6}</c> pads with zeros to six digits. <c>INV-{yyyy}-{n:6}</c> gives <c>INV-2026-000042</c>. Digits are always
/// 0-9, whatever the user's language.
/// </summary>
public sealed partial class DocumentNumberFormat
{
    public DocumentNumberFormat(string pattern)
    {
        var tokens = Token().Matches(pattern);
        if (tokens.Count(t => t.Groups["name"].Value == "n") != 1 || Token().Replace(pattern, "").AsSpan().IndexOfAny('{', '}') >= 0)
            throw new ArgumentException($"'{pattern}' needs exactly one {{n}}, and only {{yyyy}}, {{yy}}, {{mm}} beside it.", nameof(pattern));
        Pattern = pattern;
    }

    public string Pattern { get; }

    public string Format(int number, DateOnly date)
    {
        if (number < 1) throw new ArgumentOutOfRangeException(nameof(number), number, "Numbers start at 1.");
        return Token().Replace(Pattern, token => token.Groups["name"].Value switch
        {
            "yyyy" => date.Year.ToString("D4", CultureInfo.InvariantCulture),
            "yy" => (date.Year % 100).ToString("D2", CultureInfo.InvariantCulture),
            "mm" => date.Month.ToString("D2", CultureInfo.InvariantCulture),
            _ => number.ToString("D" + (token.Groups["width"].Success ? token.Groups["width"].Value : "1"), CultureInfo.InvariantCulture)
        });
    }

    [GeneratedRegex(@"\{(?<name>yyyy|yy|mm)\}|\{(?<name>n)(?::(?<width>[1-9]))?\}")]
    private static partial Regex Token();
}
