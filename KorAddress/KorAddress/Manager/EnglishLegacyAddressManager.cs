using System.Data;
using System.Text.RegularExpressions;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.Manager;

public sealed partial class EnglishLegacyAddressManager(IConfiguration? configuration = null) : IEnglishLegacyAddressManager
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

    public LegacyParsedAddress Parse(string rawAddress)
    {
        var working = (rawAddress ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(working))
        {
            return new LegacyParsedAddress(
                rawAddress ?? string.Empty,
                null,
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

        string? legalEmdName = null;
        string? legalRiName = null;
        bool isMountain = false;
        int? mainNo = null;
        int? subNo = null;
        int jibunSegmentIndex = -1;

        for (int i = 0; i < segments.Count; i++)
        {
            var m = NumberFirstJibunRegex().Match(segments[i]);
            if (!m.Success)
            {
                m = NameFirstJibunRegex().Match(segments[i]);
            }

            if (m.Success)
            {
                jibunSegmentIndex = i;
                isMountain = m.Groups["mountain"].Success;
                mainNo = int.Parse(m.Groups["main"].Value);
                if (m.Groups["sub"].Success && int.TryParse(m.Groups["sub"].Value, out var s))
                {
                    subNo = s;
                }

                legalEmdName = m.Groups["emd"].Value.Trim();
                if (m.Groups["ri"].Success)
                {
                    legalRiName = m.Groups["ri"].Value.Trim();
                }

                break;
            }
        }

        string? detailAddress = null;
        string? sigunguEng = null;
        string? sidoEng = null;

        if (jibunSegmentIndex > 0)
        {
            detailAddress = string.Join(", ", segments.Take(jibunSegmentIndex));
        }

        if (jibunSegmentIndex >= 0)
        {
            var afterJibun = segments.Skip(jibunSegmentIndex + 1).ToList();

            if (afterJibun.Count > 0 && afterJibun[0].EndsWith("-ri", StringComparison.OrdinalIgnoreCase))
            {
                legalRiName ??= afterJibun[0];
                afterJibun = afterJibun.Skip(1).ToList();
            }

            if (afterJibun.Count == 1)
            {
                if (SidoAliases.TryGetValue(afterJibun[0], out var canonicalSido))
                {
                    sidoEng = canonicalSido;
                }
                else if (afterJibun[0].EndsWith("-gu", StringComparison.OrdinalIgnoreCase) ||
                         afterJibun[0].EndsWith("-gun", StringComparison.OrdinalIgnoreCase) ||
                         afterJibun[0].EndsWith("-si", StringComparison.OrdinalIgnoreCase))
                {
                    sigunguEng = afterJibun[0];
                }
                else
                {
                    sidoEng = afterJibun[0];
                }
            }
            else if (afterJibun.Count >= 2)
            {
                sigunguEng = string.Join(", ", afterJibun.Take(afterJibun.Count - 1));
                sidoEng = SidoAliases.TryGetValue(afterJibun[^1], out var canonicalSido)
                    ? canonicalSido
                    : afterJibun[^1];
            }
        }

        var jibunNumber = mainNo is null
            ? null
            : $"{(isMountain ? "San " : string.Empty)}{mainNo}{(subNo is null ? string.Empty : $"-{subNo}")}";

        var fullAddress = BuildFullAddress(
            detailAddress,
            jibunNumber,
            legalRiName,
            legalEmdName,
            sigunguEng,
            sidoEng,
            embeddedPostal);

        return new LegacyParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            LegalEmdName: legalEmdName,
            LegalRiName: legalRiName,
            IsMountain: isMountain,
            JibunMainNo: mainNo,
            JibunSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: embeddedPostal,
            FullAddress: fullAddress);
    }

    public LegacyParsedAddress? ConvertToLegacy(StandardParsedAddress newParsed)
    {
        if (string.IsNullOrWhiteSpace(newParsed.RoadName) || newParsed.BuildingMainNo is null)
        {
            return null;
        }

        const string sql = """
            SELECT TOP (1)
                SidoNameEng,
                SigunguNameEng,
                LegalEmdNameEng,
                LegalRiNameEng,
                MountainYn,
                JibunMainNo,
                JibunSubNo,
                PostalCode
            FROM dbo.RoadAddress_Eng
            WHERE RoadNameEng = @RoadName
              AND BuildingMainNo = @BuildingMainNo
              AND BuildingSubNo = @BuildingSubNo
              AND UndergroundYn = @UndergroundYn
              AND (@Sido IS NULL OR SidoNameEng = @Sido)
              AND (@Sigungu IS NULL OR SigunguNameEng = @Sigungu)
            OPTION (RECOMPILE);
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@RoadName", SqlDbType.VarChar, 80).Value = newParsed.RoadName;
        cmd.Parameters.Add("@BuildingMainNo", SqlDbType.Int).Value = newParsed.BuildingMainNo.Value;
        cmd.Parameters.Add("@BuildingSubNo", SqlDbType.Int).Value = newParsed.BuildingSubNo ?? 0;
        cmd.Parameters.Add("@UndergroundYn", SqlDbType.Char, 1).Value = newParsed.IsUnderground ? "1" : "0";
        cmd.Parameters.Add("@Sido", SqlDbType.VarChar, 40).Value = (object?)newParsed.Sido ?? DBNull.Value;
        cmd.Parameters.Add("@Sigungu", SqlDbType.VarChar, 40).Value = (object?)newParsed.Sigungu ?? DBNull.Value;

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var sidoEng = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigunguEng = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var emdEng = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var riEng = reader.IsDBNull(3) ? null : reader.GetString(3).Trim();
        var isMountain = reader.GetString(4).Trim() == "1";
        var mainNo = reader.GetInt32(5);
        var subNo = reader.GetInt32(6);
        var postalCode = reader.IsDBNull(7) ? newParsed.PostalCode : reader.GetString(7).Trim();

        var jibunNumber = $"{(isMountain ? "San " : string.Empty)}{mainNo}{(subNo > 0 ? $"-{subNo}" : string.Empty)}";

        var fullAddress = BuildFullAddress(
            newParsed.DetailAddress,
            jibunNumber,
            riEng,
            emdEng,
            sigunguEng,
            sidoEng,
            postalCode);

        return new LegacyParsedAddress(
            RawInput: newParsed.RawInput ?? string.Empty,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            LegalEmdName: emdEng,
            LegalRiName: riEng,
            IsMountain: isMountain,
            JibunMainNo: mainNo,
            JibunSubNo: subNo > 0 ? subNo : null,
            DetailAddress: newParsed.DetailAddress,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: postalCode,
            FullAddress: fullAddress);
    }

    #endregion

    #region Private Method

    private static string BuildFullAddress(
        string? detailAddress,
        string? jibunNumber,
        string? legalRiName,
        string? legalEmdName,
        string? sigunguEng,
        string? sidoEng,
        string? postalCode)
    {
        var streetJibun = string.Join(' ', new[] { jibunNumber, legalRiName, legalEmdName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var line1 = string.IsNullOrWhiteSpace(detailAddress)
            ? streetJibun
            : (string.IsNullOrWhiteSpace(streetJibun) ? detailAddress : $"{detailAddress}, {streetJibun}");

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
        @"^(?<mountain>San\s+)?(?<main>\d+)(?:-(?<sub>\d+))?\s+(?:(?<ri>[A-Za-z0-9\-\.\(\)\s]+?-ri)\s+)?(?<emd>[A-Za-z0-9\-\.\(\)\s]+?(?:-dong|-ga|-eup|-myeon|no))$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NumberFirstJibunRegex();

    [GeneratedRegex(
        @"^(?<emd>[A-Za-z0-9\-\.\(\)\s]+?(?:-dong|-ga|-eup|-myeon|no))\s+(?:(?<ri>[A-Za-z0-9\-\.\(\)\s]+?-ri)\s+)?(?<mountain>San\s+)?(?<main>\d+)(?:-(?<sub>\d+))?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NameFirstJibunRegex();

    #endregion
}
