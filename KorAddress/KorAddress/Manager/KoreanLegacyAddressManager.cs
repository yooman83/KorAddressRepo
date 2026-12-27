using System.Text.RegularExpressions;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.Manager;

public sealed partial class KoreanLegacyAddressManager(IConfiguration? configuration = null) : IKoreanLegacyAddressManager
{
    private readonly string _connectionString =
        configuration?.GetConnectionString("KorAddressDB")
        ?? Utils.DefaultConnectionString;
    private static readonly Dictionary<string, string> SidoAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["서울"] = "서울특별시",
        ["서울시"] = "서울특별시",
        ["서울특별시"] = "서울특별시",
        ["부산"] = "부산광역시",
        ["부산시"] = "부산광역시",
        ["부산광역시"] = "부산광역시",
        ["대구"] = "대구광역시",
        ["대구시"] = "대구광역시",
        ["대구광역시"] = "대구광역시",
        ["인천"] = "인천광역시",
        ["인천시"] = "인천광역시",
        ["인천광역시"] = "인천광역시",
        ["광주"] = "광주광역시",
        ["광주시"] = "광주광역시",
        ["광주광역시"] = "광주광역시",
        ["대전"] = "대전광역시",
        ["대전시"] = "대전광역시",
        ["대전광역시"] = "대전광역시",
        ["울산"] = "울산광역시",
        ["울산시"] = "울산광역시",
        ["울산광역시"] = "울산광역시",
        ["세종"] = "세종특별자치시",
        ["세종시"] = "세종특별자치시",
        ["세종특별자치시"] = "세종특별자치시",
        ["경기"] = "경기도",
        ["경기도"] = "경기도",
        ["강원"] = "강원특별자치도",
        ["강원도"] = "강원특별자치도",
        ["강원특별자치도"] = "강원특별자치도",
        ["충북"] = "충청북도",
        ["충청북도"] = "충청북도",
        ["충남"] = "충청남도",
        ["충청남도"] = "충청남도",
        ["전북"] = "전북특별자치도",
        ["전라북도"] = "전북특별자치도",
        ["전북특별자치도"] = "전북특별자치도",
        ["전남"] = "전라남도",
        ["전라남도"] = "전라남도",
        ["전남광주통합특별시"] = "전남광주통합특별시",
        ["경북"] = "경상북도",
        ["경상북도"] = "경상북도",
        ["경남"] = "경상남도",
        ["경상남도"] = "경상남도",
        ["제주"] = "제주특별자치도",
        ["제주도"] = "제주특별자치도",
        ["제주특별자치도"] = "제주특별자치도"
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
                IsEnglish: false,
                FullAddress: string.Empty);
        }

        string? referenceNote = null;
        var parenMatch = TrailingParensRegex().Match(working);
        if (parenMatch.Success)
        {
            referenceNote = parenMatch.Groups["note"].Value.Trim();
            working = working[..parenMatch.Index].Trim().TrimEnd(',').Trim();
        }

        string? sido = null;
        var tokens = working.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int idx = 0;

        if (idx < tokens.Length && SidoAliases.TryGetValue(tokens[idx], out var canonicalSido))
        {
            sido = canonicalSido;
            idx++;
        }

        string? sigungu = null;
        if (idx < tokens.Length && IsSigunguToken(tokens[idx]))
        {
            sigungu = tokens[idx];
            idx++;

            if (idx < tokens.Length && tokens[idx].EndsWith("구", StringComparison.Ordinal))
            {
                sigungu = $"{sigungu} {tokens[idx]}";
                idx++;
            }
        }

        var remainder = string.Join(' ', tokens[idx..]);

        string? legalEmdName = null;
        string? legalRiName = null;
        bool isMountain = false;
        int? mainNo = null;
        int? subNo = null;
        string? detailAddress = null;

        var jibunMatch = JibunRegex().Match(remainder);
        if (jibunMatch.Success)
        {
            legalEmdName = jibunMatch.Groups["emd"].Value.Trim();
            if (jibunMatch.Groups["ri"].Success)
            {
                legalRiName = jibunMatch.Groups["ri"].Value.Trim();
            }

            isMountain = jibunMatch.Groups["mountain"].Success;

            if (int.TryParse(jibunMatch.Groups["main"].Value, out var m))
            {
                mainNo = m;
            }

            if (jibunMatch.Groups["sub"].Success && int.TryParse(jibunMatch.Groups["sub"].Value, out var s))
            {
                subNo = s;
            }

            var afterJibun = remainder[(jibunMatch.Index + jibunMatch.Length)..].Trim();
            var detailMatch = DetailAddressRegex().Match(afterJibun);
            if (detailMatch.Success)
            {
                detailAddress = detailMatch.Value.Trim().TrimStart(',').Trim();
            }
            else if (!string.IsNullOrWhiteSpace(afterJibun))
            {
                detailAddress = afterJibun.TrimStart(',').Trim();
            }
        }

        var jibunNumber = mainNo is null
            ? null
            : $"{(isMountain ? "산 " : string.Empty)}{mainNo}{(subNo is null ? string.Empty : $"-{subNo}")}";

        var baseAddress = string.Join(' ', new[]
        {
            sido,
            sigungu,
            legalEmdName,
            legalRiName,
            jibunNumber
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        var fullAddress = string.IsNullOrWhiteSpace(detailAddress)
            ? baseAddress
            : string.IsNullOrWhiteSpace(baseAddress)
                ? detailAddress
                : $"{baseAddress}, {detailAddress}";

        if (!string.IsNullOrWhiteSpace(referenceNote))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? $"({referenceNote})"
                : $"{fullAddress} ({referenceNote})";
        }

        return new LegacyParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sido,
            Sigungu: sigungu,
            LegalEmdName: legalEmdName,
            LegalRiName: legalRiName,
            IsMountain: isMountain,
            JibunMainNo: mainNo,
            JibunSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: referenceNote,
            IsEnglish: false,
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
                SidoName,
                SigunguName,
                LegalEmdName,
                LegalRiName,
                MountainYn,
                JibunMainNo,
                JibunSubNo,
                PostalCode,
                SigunguBldgName,
                RegistryBldgName
            FROM dbo.RoadAddress_Kor
            WHERE RoadName = @RoadName
              AND BuildingMainNo = @BuildingMainNo
              AND BuildingSubNo = @BuildingSubNo
              AND UndergroundYn = @UndergroundYn
              AND (@Sido IS NULL OR SidoName = @Sido)
              AND (@Sigungu IS NULL OR SigunguName = @Sigungu);
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@RoadName", newParsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", newParsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", newParsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", newParsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)newParsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)newParsed.Sigungu ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var sido = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigungu = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var emdName = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var riName = reader.IsDBNull(3) ? null : reader.GetString(3).Trim();
        var isMountain = reader.GetString(4).Trim() == "1";
        var mainNo = reader.GetInt32(5);
        var subNo = reader.GetInt32(6);
        var postalCode = reader.IsDBNull(7) ? newParsed.PostalCode : reader.GetString(7).Trim();
        var sigunguBldg = reader.IsDBNull(8) ? null : reader.GetString(8).Trim();
        var registryBldg = reader.IsDBNull(9) ? null : reader.GetString(9).Trim();

        var bldgName = !string.IsNullOrWhiteSpace(sigunguBldg)
            ? sigunguBldg
            : (!string.IsNullOrWhiteSpace(registryBldg) ? registryBldg : null);

        var referenceNote = bldgName ?? newParsed.ReferenceNote;
        var jibunNumber = $"{(isMountain ? "산 " : string.Empty)}{mainNo}{(subNo > 0 ? $"-{subNo}" : string.Empty)}";
        var baseAddress = string.Join(' ', new[]
        {
            sido,
            sigungu,
            emdName,
            riName,
            jibunNumber
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        var fullAddress = string.IsNullOrWhiteSpace(newParsed.DetailAddress)
            ? baseAddress
            : string.IsNullOrWhiteSpace(baseAddress)
                ? newParsed.DetailAddress
                : $"{baseAddress}, {newParsed.DetailAddress}";

        if (!string.IsNullOrWhiteSpace(referenceNote))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? $"({referenceNote})"
                : $"{fullAddress} ({referenceNote})";
        }

        if (!string.IsNullOrWhiteSpace(postalCode))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? postalCode
                : $"{fullAddress}, {postalCode}";
        }

        return new LegacyParsedAddress(
            RawInput: newParsed.RawInput ?? string.Empty,
            Sido: sido,
            Sigungu: sigungu,
            LegalEmdName: emdName,
            LegalRiName: riName,
            IsMountain: isMountain,
            JibunMainNo: mainNo,
            JibunSubNo: subNo > 0 ? subNo : null,
            DetailAddress: newParsed.DetailAddress,
            ReferenceNote: referenceNote,
            IsEnglish: false,
            PostalCode: postalCode,
            FullAddress: fullAddress);
    }

    #endregion

    #region Private Method

    private static bool IsSigunguToken(string token) =>
        token.EndsWith("시", StringComparison.Ordinal) ||
        token.EndsWith("군", StringComparison.Ordinal) ||
        token.EndsWith("구", StringComparison.Ordinal);

    [GeneratedRegex(@"\s*\((?<note>[^()]+)\)\s*$", RegexOptions.Compiled)]
    private static partial Regex TrailingParensRegex();

    [GeneratedRegex(
        @"(?<emd>[가-힣0-9]+?(?:읍|면|동\d*가?|가))\s+(?:(?<ri>[가-힣0-9]+?리)\s+)?(?<mountain>산\s*)?(?<main>\d+)(?:\s*-\s*(?<sub>\d+))?(?:\s*번지)?",
        RegexOptions.Compiled)]
    private static partial Regex JibunRegex();

    [GeneratedRegex(
        @"^(?:,\s*)?(?<detail>(?:\d+\s*동|\d+\s*층|\d+\s*호|B?\d+\s*층|지하\s*\d+\s*층|제?\d+동\s*제?\d+호).*)$",
        RegexOptions.Compiled)]
    private static partial Regex DetailAddressRegex();

    #endregion
}
