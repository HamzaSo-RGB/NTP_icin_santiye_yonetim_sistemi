using System.Text.RegularExpressions;

namespace SantiyeYS.AI;

internal static partial class AiPrivacyFilter
{
    [GeneratedRegex("(?<!\\d)(?:\\+?90|0)?5\\d{9}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumberRegex();

    [GeneratedRegex("(?<!\\d)\\d{11}(?!\\d)", RegexOptions.CultureInvariant)]
    private static partial Regex IdentityNumberRegex();

    public static string Redact(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return IdentityNumberRegex().Replace(PhoneNumberRegex().Replace(value, "[kişisel veri]"), "[kişisel veri]");
    }
}
