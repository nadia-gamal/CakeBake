using System.Text;
using System.Text.RegularExpressions;

namespace CakeBake.Services.Helpers;

public static class PhoneNumberNormalizer
{
    private static readonly Regex ValidPhoneNumberPattern = new(
        @"\A\+?[0-9]{8,15}\z",
        RegexOptions.CultureInvariant);

    public static string Normalize(string? input)
    {
        var trimmedInput = input?.Trim();
        if (string.IsNullOrEmpty(trimmedInput))
        {
            return string.Empty;
        }

        var normalized = new StringBuilder(trimmedInput.Length);
        foreach (var character in trimmedInput)
        {
            if (char.IsWhiteSpace(character) || character is '-' or '.' or '(' or ')')
            {
                continue;
            }

            normalized.Append(character);
        }

        return normalized.ToString();
    }

    public static bool IsValid(string normalized)
    {
        return ValidPhoneNumberPattern.IsMatch(normalized);
    }
}
