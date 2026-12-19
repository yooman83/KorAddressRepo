using System.Text.RegularExpressions;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;

namespace AddressForKoreaAPI.Helper;

public static partial class Utils
{
    public static Language FindLanguage(ConvertAddressRequest? request)
    {
        if (request?.ParsedAddress is { } parsed)
        {
            if (parsed.IsEnglish)
            {
                return Language.Eng;
            }

            var combined = string.Join(" ",
                parsed.RawInput,
                parsed.Sido,
                parsed.Sigungu,
                parsed.RoadName,
                parsed.DetailAddress,
                parsed.ReferenceNote);

            return FindLanguage(combined);
        }

        return FindLanguage(request?.RawAddress);
    }

    public static Language FindLanguage(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Language.Unknown;
        }

        var hasHangul = ContainsHangulRegex().IsMatch(text);
        var hasLatin = ContainsLatinRegex().IsMatch(text);

        if (hasHangul && !hasLatin)
        {
            return Language.Kor;
        }

        if (hasLatin && !hasHangul)
        {
            return Language.Eng;
        }

        return Language.Unknown;
    }

    [GeneratedRegex(@"[\uAC00-\uD7A3]", RegexOptions.Compiled)]
    private static partial Regex ContainsHangulRegex();

    [GeneratedRegex(@"[A-Za-z]", RegexOptions.Compiled)]
    private static partial Regex ContainsLatinRegex();
}
