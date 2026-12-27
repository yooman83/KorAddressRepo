using System.Data;
using System.Text.RegularExpressions;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.Manager;

public sealed partial class EnglishStandardAddressManager(IConfiguration? configuration = null) : IEnglishStandardAddressManager
{
    private readonly string _connectionString =
        configuration?.GetConnectionString("KorAddressDB")
        ?? Utils.DefaultConnectionString;
    private static readonly Dictionary<string, string> SidoAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Seoul"] = "Seoul",
        ["Seoul-si"] = "Seoul",
        ["Busan"] = "Busan",
        ["Busan-si"] = "Busan",
        ["Daegu"] = "Daegu",
        ["Daegu-si"] = "Daegu",
        ["Incheon"] = "Incheon",
        ["Incheon-si"] = "Incheon",
        ["Gwangju"] = "Gwangju",
        ["Gwangju-si"] = "Gwangju",
        ["Daejeon"] = "Daejeon",
        ["Daejeon-si"] = "Daejeon",
        ["Ulsan"] = "Ulsan",
        ["Ulsan-si"] = "Ulsan",
        ["Sejong"] = "Sejong-si",
        ["Sejong-si"] = "Sejong-si",
        ["Gyeonggi"] = "Gyeonggi-do",
        ["Gyeonggi-do"] = "Gyeonggi-do",
        ["Gangwon"] = "Gangwon-do",
        ["Gangwon-do"] = "Gangwon-do",
        ["Chungbuk"] = "Chungcheongbuk-do",
        ["Chungcheongbuk-do"] = "Chungcheongbuk-do",
        ["Chungnam"] = "Chungcheongnam-do",
        ["Chungcheongnam-do"] = "Chungcheongnam-do",
        ["Jeonbuk"] = "Jeonbuk-do",
        ["Jeollabuk-do"] = "Jeonbuk-do",
        ["Jeonbuk-do"] = "Jeonbuk-do",
        ["Jeonnam"] = "Jeollanam-do",
        ["Jeollanam-do"] = "Jeollanam-do",
        ["Gyeongbuk"] = "Gyeongsangbuk-do",
        ["Gyeongsangbuk-do"] = "Gyeongsangbuk-do",
        ["Gyeongnam"] = "Gyeongsangnam-do",
        ["Gyeongsangnam-do"] = "Gyeongsangnam-do",
        ["Jeju"] = "Jeju-do",
        ["Jeju-do"] = "Jeju-do"
    };

    #region Public Method

    public StandardParsedAddress Parse(string rawAddress)
    {
        var working = (rawAddress ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(working))
        {
            return new StandardParsedAddress(
                rawAddress ?? string.Empty,
                null,
                null,
                null,
                false,
                null,
                null,
                null,
                null,
                IsEnglish: true,
                FullAddress: string.Empty);
        }

        working = TrailingCountryRegex().Replace(working, string.Empty).Trim().TrimEnd(',').Trim();

        string? embeddedPostal = null;
        var postalMatch = TrailingPostalRegex().Match(working);
        if (postalMatch.Success)
        {
            embeddedPostal = postalMatch.Groups["postal"].Value;
            working = working[..postalMatch.Index].Trim().TrimEnd(',').Trim();
        }

        var segments = working
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        string? roadNameEng = null;
        bool isUnderground = false;
        int? mainNo = null;
        int? subNo = null;
        int streetSegmentIndex = -1;

        for (int i = 0; i < segments.Count; i++)
        {
            var m = EnglishRoadAndBuildingRegex().Match(segments[i]);
            if (m.Success)
            {
                streetSegmentIndex = i;
                isUnderground = m.Groups["underground"].Success;
                mainNo = int.Parse(m.Groups["main"].Value);
                if (m.Groups["sub"].Success && int.TryParse(m.Groups["sub"].Value, out var s))
                {
                    subNo = s;
                }
                roadNameEng = m.Groups["road"].Value.Trim();
                break;
            }
        }

        string? detailAddress = null;
        string? sigunguEng = null;
        string? sidoEng = null;

        if (streetSegmentIndex > 0)
        {
            detailAddress = string.Join(", ", segments.Take(streetSegmentIndex));
        }

        if (streetSegmentIndex >= 0)
        {
            var afterStreet = segments.Skip(streetSegmentIndex + 1).ToList();
            if (afterStreet.Count == 1)
            {
                if (SidoAliases.TryGetValue(afterStreet[0], out var canonicalSido))
                {
                    sidoEng = canonicalSido;
                }
                else if (afterStreet[0].EndsWith("-gu", StringComparison.OrdinalIgnoreCase) ||
                         afterStreet[0].EndsWith("-gun", StringComparison.OrdinalIgnoreCase) ||
                         afterStreet[0].EndsWith("-si", StringComparison.OrdinalIgnoreCase))
                {
                    sigunguEng = afterStreet[0];
                }
                else
                {
                    sidoEng = afterStreet[0];
                }
            }
            else if (afterStreet.Count >= 2)
            {
                sigunguEng = string.Join(", ", afterStreet.Take(afterStreet.Count - 1));
                sidoEng = SidoAliases.TryGetValue(afterStreet[^1], out var canonicalSido)
                    ? canonicalSido
                    : afterStreet[^1];
            }
        }

        var fullAddress = BuildFullAddress(
            detailAddress,
            roadNameEng,
            isUnderground,
            mainNo,
            subNo,
            sigunguEng,
            sidoEng,
            embeddedPostal);

        return new StandardParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            RoadName: roadNameEng,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: embeddedPostal,
            FullAddress: fullAddress);
    }

    public StandardParsedAddress? ConvertToStandard(LegacyParsedAddress oldParsed)
    {
        if (string.IsNullOrWhiteSpace(oldParsed.LegalEmdName) || oldParsed.JibunMainNo is null)
        {
            return null;
        }

        const string sql = """
            SELECT TOP (1)
                SidoNameEng,
                SigunguNameEng,
                RoadNameEng,
                UndergroundYn,
                BuildingMainNo,
                BuildingSubNo,
                PostalCode
            FROM dbo.EngAddress
            WHERE LegalEmdNameEng = @LegalEmdName
              AND MountainYn = @MountainYn
              AND JibunMainNo = @JibunMainNo
              AND JibunSubNo = @JibunSubNo
              AND (@Sido IS NULL OR SidoNameEng = @Sido)
              AND (@Sigungu IS NULL OR SigunguNameEng = @Sigungu)
              AND (@LegalRiName IS NULL OR LegalRiNameEng = @LegalRiName)
            ORDER BY RepJibunYn DESC
            OPTION (RECOMPILE);
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@LegalEmdName", SqlDbType.VarChar, 40).Value = oldParsed.LegalEmdName;
        cmd.Parameters.Add("@MountainYn", SqlDbType.Char, 1).Value = oldParsed.IsMountain ? "1" : "0";
        cmd.Parameters.Add("@JibunMainNo", SqlDbType.Int).Value = oldParsed.JibunMainNo.Value;
        cmd.Parameters.Add("@JibunSubNo", SqlDbType.Int).Value = oldParsed.JibunSubNo ?? 0;
        cmd.Parameters.Add("@Sido", SqlDbType.VarChar, 40).Value = (object?)oldParsed.Sido ?? DBNull.Value;
        cmd.Parameters.Add("@Sigungu", SqlDbType.VarChar, 40).Value = (object?)oldParsed.Sigungu ?? DBNull.Value;
        cmd.Parameters.Add("@LegalRiName", SqlDbType.VarChar, 40).Value = (object?)oldParsed.LegalRiName ?? DBNull.Value;

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var sidoEng = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigunguEng = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var roadNameEng = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var isUnderground = reader.GetString(3).Trim() == "1";
        var mainNo = reader.GetInt32(4);
        var subNo = reader.GetInt32(5);
        var postalCode = reader.IsDBNull(6) ? oldParsed.PostalCode : reader.GetString(6).Trim();

        var fullAddress = BuildFullAddress(
            oldParsed.DetailAddress,
            roadNameEng,
            isUnderground,
            mainNo,
            subNo > 0 ? subNo : null,
            sigunguEng,
            sidoEng,
            postalCode);

        return new StandardParsedAddress(
            RawInput: oldParsed.RawInput,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            RoadName: roadNameEng,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo > 0 ? subNo : null,
            DetailAddress: oldParsed.DetailAddress,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: postalCode,
            FullAddress: fullAddress);
    }

    #endregion

    #region Private Method

    private static string BuildFullAddress(
        string? detailAddress,
        string? roadNameEng,
        bool isUnderground,
        int? mainNo,
        int? subNo,
        string? sigunguEng,
        string? sidoEng,
        string? postalCode)
    {
        var buildingNumber = mainNo is null
            ? null
            : $"{(isUnderground ? "B" : string.Empty)}{mainNo}{(subNo is > 0 ? $"-{subNo}" : string.Empty)}";

        var street = string.Join(' ', new[] { buildingNumber, roadNameEng }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var line1 = string.IsNullOrWhiteSpace(detailAddress)
            ? street
            : (string.IsNullOrWhiteSpace(street) ? detailAddress : $"{detailAddress}, {street}");

        var region = string.Join(", ", new[] { sigunguEng, sidoEng }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var line2 = string.IsNullOrWhiteSpace(postalCode)
            ? region
            : (string.IsNullOrWhiteSpace(region) ? postalCode : $"{region} {postalCode}");

        return string.Join(", ", new[] { line1, line2, "Republic of Korea" }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    [GeneratedRegex(@"(?:,\s*|\s+)(?:Republic of Korea|South Korea|Korea)\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex TrailingCountryRegex();

    [GeneratedRegex(@"(?:,\s*|\s+)(?<postal>\d{5})\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingPostalRegex();

    [GeneratedRegex(
        @"^(?<underground>B)?(?<main>\d+)(?:-(?<sub>\d+))?\s+(?<road>[A-Za-z0-9\-\.\s]+?(?:daero|ro|gil)(?:\s+\d+(?:-?(?:beon)?gil))?)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex EnglishRoadAndBuildingRegex();

    #endregion
}
