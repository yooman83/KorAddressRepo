using System.Text.RegularExpressions;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.Manager;

public sealed partial class KoreanStandardAddressManager(IConfiguration? configuration = null) : IKoreanStandardAddressManager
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

    public StandardParsedAddress Parse(string rawAddress)
    {
        var working = (rawAddress ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(working))
        {
            return new StandardParsedAddress(
                RawInput: rawAddress ?? string.Empty,
                Sido: null,
                Sigungu: null,
                RoadName: null,
                IsUnderground: false,
                BuildingMainNo: null,
                BuildingSubNo: null,
                DetailAddress: null,
                ReferenceNote: null,
                FullAddress: string.Empty);
        }

        // 1. Capture trailing parenthetical reference note: e.g. "(역삼동, 강남파이낸스센터)"
        string? referenceNote = null;
        var parenMatch = TrailingParensRegex().Match(working);
        if (parenMatch.Success)
        {
            referenceNote = parenMatch.Groups["note"].Value.Trim();
            working = working[..parenMatch.Index].Trim().TrimEnd(',').Trim();
        }

        // 2. Match 시/도 at start
        string? sido = null;
        var tokens = working.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int idx = 0;

        if (idx < tokens.Length && SidoAliases.TryGetValue(tokens[idx], out var canonicalSido))
        {
            sido = canonicalSido;
            idx++;
        }

        // 3. Match 시/군/구 (handles both "강남구" and "수원시 영통구" / "성남시 분당구")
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

        // 4. Extract 도로명 + (지하) + 건물본번(-건물부번) + 상세주소
        string? roadName = null;
        bool isUnderground = false;
        int? mainNo = null;
        int? subNo = null;
        string? detailAddress = null;

        var roadMatch = RoadAndBuildingRegex().Match(remainder);
        if (roadMatch.Success)
        {
            roadName = roadMatch.Groups["road"].Value.Trim();
            isUnderground = roadMatch.Groups["underground"].Success;

            if (int.TryParse(roadMatch.Groups["main"].Value, out var m))
                mainNo = m;

            if (roadMatch.Groups["sub"].Success && int.TryParse(roadMatch.Groups["sub"].Value, out var s))
                subNo = s;

            var afterBuilding = remainder[(roadMatch.Index + roadMatch.Length)..].Trim();
            var detailMatch = DetailAddressRegex().Match(afterBuilding);
            if (detailMatch.Success)
            {
                detailAddress = detailMatch.Value.Trim().TrimStart(',').Trim();
            }
            else if (!string.IsNullOrWhiteSpace(afterBuilding))
            {
                detailAddress = afterBuilding.TrimStart(',').Trim();
            }
        }

        var buildingNumber = mainNo is null
            ? null
            : $"{(isUnderground ? "지하" : string.Empty)}{mainNo}{(subNo is null ? string.Empty : $"-{subNo}")}";
        var fullAddress = string.Join(' ', new[]
        {
            sido,
            sigungu,
            roadName,
            buildingNumber,
            detailAddress,
            referenceNote is null ? null : $"({referenceNote})"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        return new StandardParsedAddress(
            RawInput: rawAddress ?? string.Empty,
            Sido: sido,
            Sigungu: sigungu,
            RoadName: roadName,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo,
            DetailAddress: detailAddress,
            ReferenceNote: referenceNote,
            FullAddress: fullAddress
        );
    }

    public StandardParsedAddress? ConvertToStandard(LegacyParsedAddress oldParsed)
    {
        if (string.IsNullOrWhiteSpace(oldParsed.LegalEmdName) || oldParsed.JibunMainNo is null)
        {
            return null;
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
                k.RegistryBldgName,
                k.LegalEmdName
            FROM (
                SELECT k1.RoadAddrMgmtNo, 1 AS Priority
                FROM dbo.RoadAddress_Kor AS k1
                WHERE k1.LegalEmdName = @LegalEmdName
                  AND k1.MountainYn = @MountainYn
                  AND k1.JibunMainNo = @JibunMainNo
                  AND k1.JibunSubNo = @JibunSubNo
                  AND (@Sido IS NULL OR k1.SidoName = @Sido)
                  AND (@Sigungu IS NULL OR k1.SigunguName = @Sigungu)
                  AND (@LegalRiName IS NULL OR k1.LegalRiName = @LegalRiName)
                UNION ALL
                SELECT j.RoadAddrMgmtNo, 2 AS Priority
                FROM dbo.RelatedJibun_Kor AS j
                WHERE j.LegalEmdName = @LegalEmdName
                  AND j.MountainYn = @MountainYn
                  AND j.JibunMainNo = @JibunMainNo
                  AND j.JibunSubNo = @JibunSubNo
                  AND (@Sido IS NULL OR j.SidoName = @Sido)
                  AND (@Sigungu IS NULL OR j.SigunguName = @Sigungu)
                  AND (@LegalRiName IS NULL OR j.LegalRiName = @LegalRiName)
            ) AS m
            INNER JOIN dbo.RoadAddress_Kor AS k
                ON m.RoadAddrMgmtNo = k.RoadAddrMgmtNo
            ORDER BY m.Priority;
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@LegalEmdName", oldParsed.LegalEmdName);
        cmd.Parameters.AddWithValue("@MountainYn", oldParsed.IsMountain ? "1" : "0");
        cmd.Parameters.AddWithValue("@JibunMainNo", oldParsed.JibunMainNo.Value);
        cmd.Parameters.AddWithValue("@JibunSubNo", oldParsed.JibunSubNo ?? 0);
        cmd.Parameters.AddWithValue("@Sido", (object?)oldParsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)oldParsed.Sigungu ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@LegalRiName", (object?)oldParsed.LegalRiName ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var sido = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigungu = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var roadName = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var isUnderground = reader.GetString(3).Trim() == "1";
        var mainNo = reader.GetInt32(4);
        var subNo = reader.GetInt32(5);
        var postalCode = reader.IsDBNull(6) ? oldParsed.PostalCode : reader.GetString(6).Trim();
        var sigunguBldg = reader.IsDBNull(7) ? null : reader.GetString(7).Trim();
        var registryBldg = reader.IsDBNull(8) ? null : reader.GetString(8).Trim();
        var emdName = reader.IsDBNull(9) ? oldParsed.LegalEmdName : reader.GetString(9).Trim();

        var bldgName = !string.IsNullOrWhiteSpace(sigunguBldg)
            ? sigunguBldg
            : (!string.IsNullOrWhiteSpace(registryBldg) ? registryBldg : null);

        var referenceNote = string.Join(", ",
            new[] { emdName, bldgName }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (string.IsNullOrWhiteSpace(referenceNote))
        {
            referenceNote = oldParsed.ReferenceNote;
        }

        var buildingNumber = $"{(isUnderground ? "지하" : string.Empty)}{mainNo}{(subNo > 0 ? $"-{subNo}" : string.Empty)}";
        var fullAddress = string.Join(' ', new[]
        {
            sido,
            sigungu,
            roadName,
            buildingNumber,
            oldParsed.DetailAddress,
            string.IsNullOrWhiteSpace(referenceNote) ? null : $"({referenceNote})"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        if (!string.IsNullOrWhiteSpace(postalCode))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? postalCode
                : $"{fullAddress}, {postalCode}";
        }

        return new StandardParsedAddress(
            RawInput: oldParsed.RawInput,
            Sido: sido,
            Sigungu: sigungu,
            RoadName: roadName,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo > 0 ? subNo : null,
            DetailAddress: oldParsed.DetailAddress,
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

    // Matches Korean road names ending in 대로/로/길 (including numbered 길 like 62길 or 288번길),
    // optional '지하', main building number, and optional '-sub' number.
    [GeneratedRegex(
        @"(?<road>[가-힣A-Za-z0-9·\-]+?(?:대로|로|길)(?:\s*\d+번?길)?)\s+(?<underground>지하\s*)?(?<main>\d+)(?:\s*-\s*(?<sub>\d+))?",
        RegexOptions.Compiled)]
    private static partial Regex RoadAndBuildingRegex();

    // Extracts 동/층/호 or comma-separated detail segments after the building number.
    [GeneratedRegex(
        @"^(?:,\s*)?(?<detail>(?:\d+\s*동|\d+\s*층|\d+\s*호|B?\d+\s*층|지하\s*\d+\s*층|제?\d+동\s*제?\d+호).*)$",
        RegexOptions.Compiled)]
    private static partial Regex DetailAddressRegex();

    #endregion
}