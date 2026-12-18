using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

public sealed record StandardizedEnglishAddress(
    string RoadAddrMgmtNo,
    string Line1,
    string Line2,
    string Line3,
    string PostalCode
)
{
    public string[] Lines => [Line1, Line2, Line3];
    public string SingleLine => $"{Line1}, {Line2}, {Line3}";
}

public static partial class EnglishAddressConverter
{
    public const string DefaultConnectionString =
        @"Server=(localdb)\MSSQLLocalDB;Database=TestDB;Integrated Security=True;TrustServerCertificate=True;";

    /// <summary>
    /// Looks up a parsed Korean road-name address in TestDB (RoadAddress_Kor + RoadAddress_Eng)
    /// and formats it into standardized English postal lines.
    /// </summary>
    public static StandardizedEnglishAddress? ToEnglishLines(
        this ParsedKoreanAddress parsed,
        string? connectionString = null)
    {
        if (string.IsNullOrWhiteSpace(parsed.RoadName) || parsed.BuildingMainNo is null)
        {
            return null;
        }

        var connStr = string.IsNullOrWhiteSpace(connectionString)
            ? DefaultConnectionString
            : connectionString;

        const string sql = """
            SELECT TOP (1)
                e.RoadAddrMgmtNo,
                e.SidoNameEng,
                e.SigunguNameEng,
                e.LegalEmdNameEng,
                e.LegalRiNameEng,
                e.RoadNameEng,
                e.UndergroundYn,
                e.BuildingMainNo,
                e.BuildingSubNo,
                e.PostalCode
            FROM dbo.RoadAddress_Kor AS k
            INNER JOIN dbo.RoadAddress_Eng AS e
                ON k.RoadAddrMgmtNo = e.RoadAddrMgmtNo
            WHERE k.RoadName = @RoadName
              AND k.BuildingMainNo = @BuildingMainNo
              AND k.BuildingSubNo = @BuildingSubNo
              AND k.UndergroundYn = @UndergroundYn
              AND (@Sido IS NULL OR k.SidoName = @Sido)
              AND (@Sigungu IS NULL OR k.SigunguName = @Sigungu);
            """;

        using var conn = new SqlConnection(connStr);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@RoadName", parsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", parsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", parsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", parsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)parsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)parsed.Sigungu ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var mgmtNo = reader.GetString(0).Trim();
        var sidoEng = reader.IsDBNull(1) ? string.Empty : reader.GetString(1).Trim();
        var sigunguEng = reader.IsDBNull(2) ? string.Empty : reader.GetString(2).Trim();
        var emdEng = reader.IsDBNull(3) ? string.Empty : reader.GetString(3).Trim();
        var riEng = reader.IsDBNull(4) ? string.Empty : reader.GetString(4).Trim();
        var roadEng = reader.IsDBNull(5) ? string.Empty : reader.GetString(5).Trim();
        var undergroundYn = reader.GetString(6).Trim();
        var mainNo = reader.GetInt32(7);
        var subNo = reader.GetInt32(8);
        var postalCode = reader.IsDBNull(9) ? string.Empty : reader.GetString(9).Trim();

        var bldgNo = subNo > 0 ? $"{mainNo}-{subNo}" : $"{mainNo}";
        if (undergroundYn == "1")
        {
            bldgNo = $"B{bldgNo}";
        }

        var streetPart = string.IsNullOrEmpty(riEng)
            ? $"{bldgNo} {roadEng}"
            : $"{bldgNo} {roadEng}, {emdEng}";

        var detailEng = FormatDetailAddressEnglish(parsed.DetailAddress);
        var line1 = string.IsNullOrEmpty(detailEng)
            ? streetPart
            : $"{detailEng}, {streetPart}";

        var regionParts = new List<string>();
        if (!string.IsNullOrEmpty(sigunguEng))
        {
            regionParts.Add(sigunguEng);
        }
        if (!string.IsNullOrEmpty(sidoEng))
        {
            regionParts.Add(sidoEng);
        }

        var region = string.Join(", ", regionParts);
        var line2 = string.IsNullOrEmpty(postalCode)
            ? region
            : $"{region} {postalCode}".Trim();

        return new StandardizedEnglishAddress(
            RoadAddrMgmtNo: mgmtNo,
            Line1: line1,
            Line2: line2,
            Line3: "Republic of Korea",
            PostalCode: postalCode
        );
    }

    private static string FormatDetailAddressEnglish(string? detailAddress)
    {
        if (string.IsNullOrWhiteSpace(detailAddress))
        {
            return string.Empty;
        }

        var result = detailAddress.Trim();
        result = BasementFloorRegex().Replace(result, "B$1");
        result = FloorRegex().Replace(result, "$1F");
        result = DongRegex().Replace(result, "Bldg. $1");
        result = HoRegex().Replace(result, "#$1");
        result = MultiSpaceRegex().Replace(result, " ").Trim();
        return result;
    }

    [GeneratedRegex(@"지하\s*(\d+)\s*층", RegexOptions.Compiled)]
    private static partial Regex BasementFloorRegex();

    [GeneratedRegex(@"B?(\d+)\s*층", RegexOptions.Compiled)]
    private static partial Regex FloorRegex();

    [GeneratedRegex(@"제?(\d+)\s*동", RegexOptions.Compiled)]
    private static partial Regex DongRegex();

    [GeneratedRegex(@"제?(\d+)\s*호", RegexOptions.Compiled)]
    private static partial Regex HoRegex();

    [GeneratedRegex(@"\s{2,}", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();
}
