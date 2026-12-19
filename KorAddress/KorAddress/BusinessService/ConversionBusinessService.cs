using System.Text.RegularExpressions;
using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Model;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.BusinessService;

public sealed partial class ConversionBusinessService(
    IConfiguration configuration,
    IKoreanAddressStandardizer koreanAddressStandardizer,
    IEnglishAddressStandardizer englishAddressStandardizer) : IConversionBusinessService
{
    private readonly string _connectionString =
        configuration.GetConnectionString("TestDB")
        ?? EnglishAddressConverter.DefaultConnectionString;

    public StandardResponse ConvertToKoreanStandard(ConvertAddressRequest? request, Language language)
    {
        ParsedAddress? parsed = null;

        if (language == Language.Kor)
        {
            parsed = request!.RawAddress is not null
                ? koreanAddressStandardizer.Parse(request.RawAddress)
                : request.ParsedAddress!;

            if (string.IsNullOrWhiteSpace(parsed.PostalCode))
            {
                var englishAddress = parsed.ToEnglishLines(_connectionString);
                if (englishAddress is not null)
                {
                    parsed = parsed with { PostalCode = englishAddress.PostalCode };
                }
            }

            if (string.IsNullOrWhiteSpace(parsed.FullAddress))
            {
                parsed = parsed with { FullAddress = BuildKoreanFullAddress(parsed) };
            }
            else if (!string.IsNullOrWhiteSpace(parsed.PostalCode) &&
                     !parsed.FullAddress.TrimEnd().EndsWith(parsed.PostalCode, StringComparison.Ordinal))
            {
                parsed = parsed with { FullAddress = $"{parsed.FullAddress}, {parsed.PostalCode}" };
            }
        }
        else if (language == Language.Eng)
        {
            var engParsed = request!.RawAddress is not null
                ? englishAddressStandardizer.Parse(request.RawAddress)
                : request.ParsedAddress!;

            parsed = ConvertEnglishToKoreanParsed(engParsed);
        }

        return new StandardResponse { ParsedAddress = parsed };
    }

    private ParsedAddress ConvertEnglishToKoreanParsed(ParsedAddress engParsed)
    {
        if (string.IsNullOrWhiteSpace(engParsed.RoadName) || engParsed.BuildingMainNo is null)
        {
            throw new InvalidOperationException("Could not parse an English road name and building number.");
        }

        const string sql = """
            SELECT TOP (1)
                k.SidoName,
                k.SigunguName,
                k.RoadName,
                k.UndergroundYn,
                k.BuildingMainNo,
                k.BuildingSubNo,
                k.PostalCode,
                k.SigunguBldgName,
                k.RegistryBldgName
            FROM dbo.RoadAddress_Eng AS e
            INNER JOIN dbo.RoadAddress_Kor AS k
                ON e.RoadAddrMgmtNo = k.RoadAddrMgmtNo
            WHERE e.RoadNameEng = @RoadName
              AND e.BuildingMainNo = @BuildingMainNo
              AND e.BuildingSubNo = @BuildingSubNo
              AND e.UndergroundYn = @UndergroundYn
              AND (@Sido IS NULL OR e.SidoNameEng = @Sido)
              AND (@Sigungu IS NULL OR e.SigunguNameEng = @Sigungu);
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@RoadName", engParsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", engParsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", engParsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", engParsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)engParsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)engParsed.Sigungu ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Matching Korean road-name address was not found in TestDB.");
        }

        var sido = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigungu = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var roadName = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var isUnderground = reader.GetString(3).Trim() == "1";
        var mainNo = reader.GetInt32(4);
        var subNo = reader.GetInt32(5);
        var postalCode = reader.IsDBNull(6) ? engParsed.PostalCode : reader.GetString(6).Trim();
        var sigunguBldg = reader.IsDBNull(7) ? null : reader.GetString(7).Trim();
        var registryBldg = reader.IsDBNull(8) ? null : reader.GetString(8).Trim();

        var bldgName = !string.IsNullOrWhiteSpace(sigunguBldg)
            ? sigunguBldg
            : (!string.IsNullOrWhiteSpace(registryBldg) ? registryBldg : null);

        var detailKo = FormatDetailToKorean(engParsed.DetailAddress);
        var referenceNote = bldgName ?? engParsed.ReferenceNote;

        var result = new ParsedAddress(
            RawInput: engParsed.RawInput,
            Sido: sido,
            Sigungu: sigungu,
            RoadName: roadName,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo > 0 ? subNo : null,
            DetailAddress: detailKo,
            ReferenceNote: referenceNote,
            IsEnglish: false,
            PostalCode: postalCode);

        return result with { FullAddress = BuildKoreanFullAddress(result) };
    }

    private static string BuildKoreanFullAddress(ParsedAddress parsed)
    {
        var bldgNo = parsed.BuildingMainNo is not null
            ? (parsed.BuildingSubNo is > 0
                ? $"{parsed.BuildingMainNo}-{parsed.BuildingSubNo}"
                : $"{parsed.BuildingMainNo}")
            : null;

        if (!string.IsNullOrEmpty(bldgNo) && parsed.IsUnderground)
        {
            bldgNo = $"지하 {bldgNo}";
        }

        var fullAddress = string.Join(" ",
            new[] { parsed.Sido, parsed.Sigungu, parsed.RoadName, bldgNo }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

        if (!string.IsNullOrWhiteSpace(parsed.DetailAddress))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? parsed.DetailAddress
                : $"{fullAddress}, {parsed.DetailAddress}";
        }

        if (!string.IsNullOrWhiteSpace(parsed.ReferenceNote))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? $"({parsed.ReferenceNote})"
                : $"{fullAddress} ({parsed.ReferenceNote})";
        }

        if (!string.IsNullOrWhiteSpace(parsed.PostalCode))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? parsed.PostalCode
                : $"{fullAddress}, {parsed.PostalCode}";
        }

        return fullAddress;
    }

    private static string? FormatDetailToKorean(string? detailAddress)
    {
        if (string.IsNullOrWhiteSpace(detailAddress))
        {
            return null;
        }

        var result = detailAddress.Trim();
        result = EngBasementRegex().Replace(result, "지하 $1층");
        result = EngFloorRegex().Replace(result, "$1층");
        result = EngBldgRegex().Replace(result, "$1동");
        result = EngRoomRegex().Replace(result, "$1호");
        result = MultiSpaceRegex().Replace(result, " ").Trim();
        return result;
    }

    [GeneratedRegex(@"\bB(\d+)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EngBasementRegex();

    [GeneratedRegex(@"\b(\d+)\s*(?:F|Fl\.?)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EngFloorRegex();

    [GeneratedRegex(@"\bBldg\.?\s*(\d+)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EngBldgRegex();

    [GeneratedRegex(@"(?:#|Rm\.?\s*)(\d+)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EngRoomRegex();

    [GeneratedRegex(@"\s{2,}", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();
}
