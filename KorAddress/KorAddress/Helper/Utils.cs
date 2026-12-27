using System.Text.RegularExpressions;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using Microsoft.Extensions.Configuration;

namespace AddressForKoreaAPI.Helper;

public static partial class Utils
{
    public static string DefaultConnectionString => GetConnectionString(null);

    #region Public Method

    public static string GetConnectionString(IConfiguration? configuration)
    {
        var connStr = configuration?.GetConnectionString("KorAddressDB");
        if (!string.IsNullOrWhiteSpace(connStr))
        {
            return connStr;
        }

        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{env}.json", optional: true)
            .AddUserSecrets(typeof(Utils).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        return config.GetConnectionString("KorAddressDB")
            ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:KorAddressDB' is not configured.");
    }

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

        if (request?.LegacyParsedAddress is { } legacy)
        {
            if (legacy.IsEnglish)
            {
                return Language.Eng;
            }

            var combined = string.Join(" ",
                legacy.RawInput,
                legacy.Sido,
                legacy.Sigungu,
                legacy.LegalEmdName,
                legacy.LegalRiName,
                legacy.DetailAddress,
                legacy.ReferenceNote);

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

    public static AddressType FindAddressType(string? rawAddress)
    {
        if (string.IsNullOrWhiteSpace(rawAddress))
        {
            return AddressType.Unknown;
        }

        // Ignore trailing parenthetical reference notes like "(역삼동, 강남파이낸스센터)"
        var working = TrailingParensRegex().Replace(rawAddress.Trim(), string.Empty).Trim().TrimEnd(',').Trim();

        if (KoreanRoadNameRegex().IsMatch(working) || EnglishRoadNameRegex().IsMatch(working))
        {
            return AddressType.NewRoadNameAddr;
        }

        if (KoreanJibunRegex().IsMatch(working) || EnglishJibunRegex().IsMatch(working))
        {
            return AddressType.OldJibunAddr;
        }

        return AddressType.Unknown;
    }

    #endregion

    #region Private Method

    [GeneratedRegex(@"[\uAC00-\uD7A3]", RegexOptions.Compiled)]
    private static partial Regex ContainsHangulRegex();

    [GeneratedRegex(@"[A-Za-z]", RegexOptions.Compiled)]
    private static partial Regex ContainsLatinRegex();

    [GeneratedRegex(@"\s*\([^()]+\)\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingParensRegex();

    [GeneratedRegex(
        @"[가-힣A-Za-z0-9·\-]+?(?:대로|로|길)(?:\s*\d+번?길)?\s+(?:지하\s*)?\d+(?:\s*-\s*\d+)?",
        RegexOptions.Compiled)]
    private static partial Regex KoreanRoadNameRegex();

    [GeneratedRegex(
        @"(?:^|,\s*|\s+)B?\d+(?:-\d+)?\s+[A-Za-z0-9\-\.\s]+?(?:daero|ro|gil)(?:\s+\d+(?:-?(?:beon)?gil))?(?=\s*(?:,|$))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishRoadNameRegex();

    [GeneratedRegex(
        @"[가-힣0-9]+?(?:동|가|리|읍|면)\s+(?:산\s*)?\d+(?:\s*-\s*\d+)?(?:\s*번지)?",
        RegexOptions.Compiled)]
    private static partial Regex KoreanJibunRegex();

    [GeneratedRegex(
        @"(?:(?:^|,\s*|\s+)\d+(?:-\d+)?\s*,?\s*[A-Za-z0-9\-\.\(\)\s]+?(?:-dong|-ga|-ri|-eup|-myeon|no)\b|[A-Za-z0-9\-\.\(\)\s]+?(?:-dong|-ga|-ri|-eup|-myeon|no)\s+(?:San\s*)?\d+(?:-\d+)?)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishJibunRegex();

    #endregion
}
