using System.Text.RegularExpressions;

namespace SantiyeYS.AI;

internal static partial class AiPrivacyFilter
{
    [GeneratedRegex("(?<!\\d)(?:\\+?90|0)?5\\d{9}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberRegex();

    [GeneratedRegex("(?<!\\d)\\d{11}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex IdentityNumberRegex();

    [GeneratedRegex("\\bTR\\s?\\d{2}(?:\\s?\\d{4}){5}\\s?\\d{2}\\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IbanRegex();

    [GeneratedRegex("(?i)\\b(?:adres|konum)\\s*[:=]\\s*[^;\\r\\n]+|\\b(?:[\\p{L}.-]+\\s+){0,3}(?:mahallesi|mah\\.?|sokağı|sokak|sok\\.?|caddesi|cadde|cad\\.?)\\b[^;\\r\\n,]*", RegexOptions.CultureInvariant)]
    private static partial Regex AddressRegex();

    public static string Redact(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        string redacted = IdentityNumberRegex().Replace(PhoneNumberRegex().Replace(value, "[kişisel veri]"), "[kişisel veri]");
        redacted = IbanRegex().Replace(redacted, "[kişisel veri]");
        return AddressRegex().Replace(redacted, "[adres]");
    }
}
