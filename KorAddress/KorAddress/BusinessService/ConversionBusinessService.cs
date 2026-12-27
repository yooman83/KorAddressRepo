using System.Text.RegularExpressions;
using System.Data;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Model;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.BusinessService;

public sealed partial class ConversionBusinessService(
    IConfiguration configuration,
    IKoreanStandardAddressManager koreanStandardAddressManager,
    IEnglishStandardAddressManager englishStandardAddressManager,
    IKoreanLegacyAddressManager koreanLegacyAddressManager,
    IEnglishLegacyAddressManager englishLegacyAddressManager) : IConversionBusinessService
{
    private readonly string _connectionString =
        configuration.GetConnectionString("KorAddressDB")
        ?? Utils.DefaultConnectionString;

    #region Public Method

    public StandardResponse ConvertToKoreanStandard(ConvertAddressRequest? request, Language language)
    {
        StandardParsedAddress? parsed = null;

        if (language == Language.Kor)
        {
            if (request!.LegacyParsedAddress is not null)
            {
                parsed = koreanStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
            else if (request.RawAddress is not null)
            {
                if (Utils.FindAddressType(request.RawAddress) == AddressType.OldJibunAddr)
                {
                    var korLegacy = koreanLegacyAddressManager.Parse(request.RawAddress);
                    parsed = koreanStandardAddressManager.ConvertToStandard(korLegacy)
                        ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
                else
                {
                    parsed = koreanStandardAddressManager.Parse(request.RawAddress);
                }
            }
            else
            {
                parsed = request.ParsedAddress!;
            }

            if (string.IsNullOrWhiteSpace(parsed.PostalCode))
            {
                var postalCode = LookupKoreanPostalCode(parsed);
                if (!string.IsNullOrWhiteSpace(postalCode))
                {
                    parsed = parsed with { PostalCode = postalCode };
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
            StandardParsedAddress engParsed;
            if (request!.LegacyParsedAddress is not null)
            {
                engParsed = englishStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
            else if (request.RawAddress is not null)
            {
                if (Utils.FindAddressType(request.RawAddress) == AddressType.OldJibunAddr)
                {
                    var engLegacy = englishLegacyAddressManager.Parse(request.RawAddress);
                    engParsed = englishStandardAddressManager.ConvertToStandard(engLegacy)
                        ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
                else
                {
                    engParsed = englishStandardAddressManager.Parse(request.RawAddress);
                }
            }
            else
            {
                engParsed = request.ParsedAddress!;
            }

            parsed = ConvertEnglishToKoreanParsed(engParsed);
        }

        return new StandardResponse { ParsedAddress = parsed };
    }

    public StandardResponse ConvertToEnglishStandard(ConvertAddressRequest? request, Language language)
    {
        StandardParsedAddress? parsed = null;

        if (language == Language.Eng)
        {
            if (request!.LegacyParsedAddress is not null)
            {
                parsed = englishStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
            else if (request.RawAddress is not null)
            {
                if (Utils.FindAddressType(request.RawAddress) == AddressType.OldJibunAddr)
                {
                    var engLegacy = englishLegacyAddressManager.Parse(request.RawAddress);
                    parsed = englishStandardAddressManager.ConvertToStandard(engLegacy)
                        ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
                else
                {
                    parsed = englishStandardAddressManager.Parse(request.RawAddress);
                }
            }
            else
            {
                parsed = request.ParsedAddress!;
            }

            if (string.IsNullOrWhiteSpace(parsed.PostalCode))
            {
                var postalCode = LookupEnglishPostalCode(parsed);
                if (!string.IsNullOrWhiteSpace(postalCode))
                {
                    parsed = parsed with { PostalCode = postalCode };
                }
            }

            if (string.IsNullOrWhiteSpace(parsed.FullAddress))
            {
                parsed = parsed with { FullAddress = BuildEnglishFullAddress(parsed) };
            }
            else if (!string.IsNullOrWhiteSpace(parsed.PostalCode) &&
                     !parsed.FullAddress.Contains(parsed.PostalCode, StringComparison.Ordinal))
            {
                parsed = parsed with { FullAddress = BuildEnglishFullAddress(parsed) };
            }
        }
        else if (language == Language.Kor)
        {
            StandardParsedAddress korParsed;
            if (request!.LegacyParsedAddress is not null)
            {
                korParsed = koreanStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
            else if (request.RawAddress is not null)
            {
                if (Utils.FindAddressType(request.RawAddress) == AddressType.OldJibunAddr)
                {
                    var korLegacy = koreanLegacyAddressManager.Parse(request.RawAddress);
                    korParsed = koreanStandardAddressManager.ConvertToStandard(korLegacy)
                        ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
                else
                {
                    korParsed = koreanStandardAddressManager.Parse(request.RawAddress);
                }
            }
            else
            {
                korParsed = request.ParsedAddress!;
            }

            parsed = ConvertKoreanToEnglishParsed(korParsed);
        }

        return new StandardResponse { ParsedAddress = parsed };
    }

    public LegacyResponse ConvertToKoreanLegacy(ConvertAddressRequest? request, Language language)
    {
        LegacyParsedAddress? legacy = null;

        if (request!.LegacyParsedAddress is not null)
        {
            if (language == Language.Kor)
            {
                legacy = request.LegacyParsedAddress;
            }
            else
            {
                var engStandard = englishStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                var korStandard = ConvertEnglishToKoreanParsed(engStandard);
                legacy = koreanLegacyAddressManager.ConvertToLegacy(korStandard)
                    ?? throw new InvalidOperationException("Matching Korean jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
        }
        else if (request.ParsedAddress is not null)
        {
            var korStandard = language == Language.Kor
                ? request.ParsedAddress
                : ConvertEnglishToKoreanParsed(request.ParsedAddress);

            legacy = koreanLegacyAddressManager.ConvertToLegacy(korStandard)
                ?? throw new InvalidOperationException("Matching Korean jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
        }
        else
        {
            var rawAddress = request.RawAddress!;
            var addressType = Utils.FindAddressType(rawAddress);

            if (addressType == AddressType.OldJibunAddr)
            {
                if (language == Language.Kor)
                {
                    legacy = koreanLegacyAddressManager.Parse(rawAddress);
                    if (string.IsNullOrWhiteSpace(legacy.PostalCode))
                    {
                        var resolved = koreanStandardAddressManager.ConvertToStandard(legacy);
                        if (!string.IsNullOrWhiteSpace(resolved?.PostalCode))
                        {
                            legacy = legacy with
                            {
                                PostalCode = resolved.PostalCode,
                                FullAddress = $"{legacy.FullAddress}, {resolved.PostalCode}"
                            };
                        }
                    }
                }
                else
                {
                    var engLegacy = englishLegacyAddressManager.Parse(rawAddress);
                    var engStandard = englishStandardAddressManager.ConvertToStandard(engLegacy)
                        ?? throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                    var korStandard = ConvertEnglishToKoreanParsed(engStandard);
                    legacy = koreanLegacyAddressManager.ConvertToLegacy(korStandard)
                        ?? throw new InvalidOperationException("Matching Korean jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
            }
            else
            {
                var korStandard = language == Language.Kor
                    ? koreanStandardAddressManager.Parse(rawAddress)
                    : ConvertEnglishToKoreanParsed(englishStandardAddressManager.Parse(rawAddress));

                legacy = koreanLegacyAddressManager.ConvertToLegacy(korStandard)
                    ?? throw new InvalidOperationException("Matching Korean jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
        }

        if (legacy is not null)
        {
            if (string.IsNullOrWhiteSpace(legacy.PostalCode))
            {
                var resolved = koreanStandardAddressManager.ConvertToStandard(legacy);
                if (!string.IsNullOrWhiteSpace(resolved?.PostalCode))
                {
                    legacy = legacy with { PostalCode = resolved.PostalCode };
                }
            }

            if (string.IsNullOrWhiteSpace(legacy.FullAddress))
            {
                legacy = legacy with { FullAddress = BuildKoreanLegacyFullAddress(legacy) };
            }
            else if (!string.IsNullOrWhiteSpace(legacy.PostalCode) &&
                     !legacy.FullAddress.TrimEnd().EndsWith(legacy.PostalCode, StringComparison.Ordinal))
            {
                legacy = legacy with { FullAddress = $"{legacy.FullAddress}, {legacy.PostalCode}" };
            }
        }

        return new LegacyResponse { LegacyParsedResponse = legacy };
    }
    public LegacyResponse ConvertToEnglishLegacy(ConvertAddressRequest? request, Language language)
    {
        LegacyParsedAddress? legacy = null;

        if (request!.LegacyParsedAddress is not null)
        {
            if (language == Language.Eng)
            {
                legacy = request.LegacyParsedAddress;
            }
            else
            {
                var korStandard = koreanStandardAddressManager.ConvertToStandard(request.LegacyParsedAddress)
                    ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                var engStandard = ConvertKoreanToEnglishParsed(korStandard);
                legacy = englishLegacyAddressManager.ConvertToLegacy(engStandard)
                    ?? throw new InvalidOperationException("Matching English jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
        }
        else if (request.ParsedAddress is not null)
        {
            var engStandard = language == Language.Eng
                ? request.ParsedAddress
                : ConvertKoreanToEnglishParsed(request.ParsedAddress);

            legacy = englishLegacyAddressManager.ConvertToLegacy(engStandard)
                ?? throw new InvalidOperationException("Matching English jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
        }
        else
        {
            var rawAddress = request.RawAddress!;
            var addressType = Utils.FindAddressType(rawAddress);

            if (addressType == AddressType.OldJibunAddr)
            {
                if (language == Language.Eng)
                {
                    legacy = englishLegacyAddressManager.Parse(rawAddress);
                    if (string.IsNullOrWhiteSpace(legacy.PostalCode))
                    {
                        var resolved = englishStandardAddressManager.ConvertToStandard(legacy);
                        if (!string.IsNullOrWhiteSpace(resolved?.PostalCode))
                        {
                            legacy = legacy with
                            {
                                PostalCode = resolved.PostalCode,
                                FullAddress = $"{legacy.FullAddress}, {resolved.PostalCode}"
                            };
                        }
                    }
                }
                else
                {
                    var korLegacy = koreanLegacyAddressManager.Parse(rawAddress);
                    var korStandard = koreanStandardAddressManager.ConvertToStandard(korLegacy)
                        ?? throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                    var engStandard = ConvertKoreanToEnglishParsed(korStandard);
                    legacy = englishLegacyAddressManager.ConvertToLegacy(engStandard)
                        ?? throw new InvalidOperationException("Matching English jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
                }
            }
            else
            {
                var engStandard = language == Language.Eng
                    ? englishStandardAddressManager.Parse(rawAddress)
                    : ConvertKoreanToEnglishParsed(koreanStandardAddressManager.Parse(rawAddress));

                legacy = englishLegacyAddressManager.ConvertToLegacy(engStandard)
                    ?? throw new InvalidOperationException("Matching English jibun address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
            }
        }

        if (legacy is not null)
        {
            if (string.IsNullOrWhiteSpace(legacy.PostalCode))
            {
                var resolved = englishStandardAddressManager.ConvertToStandard(legacy);
                if (!string.IsNullOrWhiteSpace(resolved?.PostalCode))
                {
                    legacy = legacy with { PostalCode = resolved.PostalCode };
                }
            }

            if (string.IsNullOrWhiteSpace(legacy.FullAddress))
            {
                legacy = legacy with { FullAddress = BuildEnglishLegacyFullAddress(legacy) };
            }
            else if (!string.IsNullOrWhiteSpace(legacy.PostalCode) &&
                     !legacy.FullAddress.Contains(legacy.PostalCode, StringComparison.Ordinal))
            {
                legacy = legacy with { FullAddress = BuildEnglishLegacyFullAddress(legacy) };
            }
        }

        return new LegacyResponse { LegacyParsedResponse = legacy };
    }

    #endregion

    #region Private Method

    private static string BuildKoreanLegacyFullAddress(LegacyParsedAddress legacy)
    {
        var jibunNo = legacy.JibunMainNo is not null
            ? $"{(legacy.IsMountain ? "산 " : string.Empty)}{legacy.JibunMainNo}{(legacy.JibunSubNo is > 0 ? $"-{legacy.JibunSubNo}" : string.Empty)}"
            : null;

        var baseAddress = string.Join(' ', new[]
        {
            legacy.Sido,
            legacy.Sigungu,
            legacy.LegalEmdName,
            legacy.LegalRiName,
            jibunNo
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        var fullAddress = string.IsNullOrWhiteSpace(legacy.DetailAddress)
            ? baseAddress
            : string.IsNullOrWhiteSpace(baseAddress)
                ? legacy.DetailAddress
                : $"{baseAddress}, {legacy.DetailAddress}";

        if (!string.IsNullOrWhiteSpace(legacy.ReferenceNote))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? $"({legacy.ReferenceNote})"
                : $"{fullAddress} ({legacy.ReferenceNote})";
        }

        if (!string.IsNullOrWhiteSpace(legacy.PostalCode))
        {
            fullAddress = string.IsNullOrWhiteSpace(fullAddress)
                ? legacy.PostalCode
                : $"{fullAddress}, {legacy.PostalCode}";
        }

        return fullAddress;
    }

    private static string BuildEnglishLegacyFullAddress(LegacyParsedAddress legacy)
    {
        var jibunNo = legacy.JibunMainNo is not null
            ? $"{(legacy.IsMountain ? "San " : string.Empty)}{legacy.JibunMainNo}{(legacy.JibunSubNo is > 0 ? $"-{legacy.JibunSubNo}" : string.Empty)}"
            : null;

        var streetJibun = string.Join(' ', new[] { jibunNo, legacy.LegalRiName, legacy.LegalEmdName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var line1 = string.IsNullOrWhiteSpace(legacy.DetailAddress)
            ? streetJibun
            : (string.IsNullOrWhiteSpace(streetJibun) ? legacy.DetailAddress : $"{legacy.DetailAddress}, {streetJibun}");

        var region = string.Join(", ", new[] { legacy.Sigungu, legacy.Sido }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

        var line2 = string.IsNullOrWhiteSpace(legacy.PostalCode)
            ? region
            : (string.IsNullOrWhiteSpace(region) ? legacy.PostalCode : $"{region} {legacy.PostalCode}");

        return string.Join(", ", new[]
        {
            line1,
            line2,
            "Republic of Korea"
        }.Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    private string? LookupKoreanPostalCode(StandardParsedAddress korParsed)
    {
        if (string.IsNullOrWhiteSpace(korParsed.RoadName) || korParsed.BuildingMainNo is null)
        {
            return null;
        }

        const string sql = """
            SELECT TOP (1) PostalCode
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
        cmd.Parameters.AddWithValue("@RoadName", korParsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", korParsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", korParsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", korParsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)korParsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)korParsed.Sigungu ?? DBNull.Value);

        var result = cmd.ExecuteScalar() as string;
        return string.IsNullOrWhiteSpace(result) ? null : result.Trim();
    }

    private string? LookupEnglishPostalCode(StandardParsedAddress engParsed)
    {
        if (string.IsNullOrWhiteSpace(engParsed.RoadName) || engParsed.BuildingMainNo is null)
        {
            return null;
        }

        const string sql = """
            SELECT TOP (1) PostalCode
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
        cmd.Parameters.Add("@RoadName", SqlDbType.VarChar, 80).Value = engParsed.RoadName;
        cmd.Parameters.Add("@BuildingMainNo", SqlDbType.Int).Value = engParsed.BuildingMainNo.Value;
        cmd.Parameters.Add("@BuildingSubNo", SqlDbType.Int).Value = engParsed.BuildingSubNo ?? 0;
        cmd.Parameters.Add("@UndergroundYn", SqlDbType.Char, 1).Value = engParsed.IsUnderground ? "1" : "0";
        cmd.Parameters.Add("@Sido", SqlDbType.VarChar, 40).Value = (object?)engParsed.Sido ?? DBNull.Value;
        cmd.Parameters.Add("@Sigungu", SqlDbType.VarChar, 40).Value = (object?)engParsed.Sigungu ?? DBNull.Value;

        var result = cmd.ExecuteScalar() as string;
        return string.IsNullOrWhiteSpace(result) ? null : result.Trim();
    }

    private StandardParsedAddress ConvertKoreanToEnglishParsed(StandardParsedAddress korParsed)
    {
        if (string.IsNullOrWhiteSpace(korParsed.RoadName) || korParsed.BuildingMainNo is null)
        {
            throw new InvalidOperationException("Could not parse a Korean road name and building number.");
        }

        const string sql = """
            SELECT TOP (1)
                e.SidoNameEng,
                e.SigunguNameEng,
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

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@RoadName", korParsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", korParsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", korParsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", korParsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)korParsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)korParsed.Sigungu ?? DBNull.Value);

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Matching English road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
        }

        var sidoEng = reader.IsDBNull(0) ? null : reader.GetString(0).Trim();
        var sigunguEng = reader.IsDBNull(1) ? null : reader.GetString(1).Trim();
        var roadEng = reader.IsDBNull(2) ? null : reader.GetString(2).Trim();
        var isUnderground = reader.GetString(3).Trim() == "1";
        var mainNo = reader.GetInt32(4);
        var subNo = reader.GetInt32(5);
        var postalCode = reader.IsDBNull(6) ? korParsed.PostalCode : reader.GetString(6).Trim();

        var detailEng = FormatDetailToEnglish(korParsed.DetailAddress);

        var result = new StandardParsedAddress(
            RawInput: korParsed.RawInput,
            Sido: sidoEng,
            Sigungu: sigunguEng,
            RoadName: roadEng,
            IsUnderground: isUnderground,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo > 0 ? subNo : null,
            DetailAddress: detailEng,
            ReferenceNote: null,
            IsEnglish: true,
            PostalCode: postalCode);

        return result with { FullAddress = BuildEnglishFullAddress(result) };
    }

    private StandardParsedAddress ConvertEnglishToKoreanParsed(StandardParsedAddress engParsed)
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
              AND (@Sigungu IS NULL OR e.SigunguNameEng = @Sigungu)
            OPTION (RECOMPILE);
            """;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@RoadName", SqlDbType.VarChar, 80).Value = engParsed.RoadName;
        cmd.Parameters.Add("@BuildingMainNo", SqlDbType.Int).Value = engParsed.BuildingMainNo.Value;
        cmd.Parameters.Add("@BuildingSubNo", SqlDbType.Int).Value = engParsed.BuildingSubNo ?? 0;
        cmd.Parameters.Add("@UndergroundYn", SqlDbType.Char, 1).Value = engParsed.IsUnderground ? "1" : "0";
        cmd.Parameters.Add("@Sido", SqlDbType.VarChar, 40).Value = (object?)engParsed.Sido ?? DBNull.Value;
        cmd.Parameters.Add("@Sigungu", SqlDbType.VarChar, 40).Value = (object?)engParsed.Sigungu ?? DBNull.Value;

        using var reader = cmd.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Matching Korean road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records).");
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

        var result = new StandardParsedAddress(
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

    private static string BuildKoreanFullAddress(StandardParsedAddress parsed)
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

    private static string BuildEnglishFullAddress(StandardParsedAddress parsed)
    {
        var bldgNo = parsed.BuildingMainNo is not null
            ? (parsed.BuildingSubNo is > 0
                ? $"{parsed.BuildingMainNo}-{parsed.BuildingSubNo}"
                : $"{parsed.BuildingMainNo}")
            : null;

        if (!string.IsNullOrEmpty(bldgNo) && parsed.IsUnderground)
        {
            bldgNo = $"B{bldgNo}";
        }

        var street = string.Join(" ",
            new[] { bldgNo, parsed.RoadName }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var line1 = string.IsNullOrWhiteSpace(parsed.DetailAddress)
            ? street
            : (string.IsNullOrWhiteSpace(street) ? parsed.DetailAddress : $"{parsed.DetailAddress}, {street}");

        var region = string.Join(", ",
            new[] { parsed.Sigungu, parsed.Sido }.Where(s => !string.IsNullOrWhiteSpace(s)));

        var line2 = string.IsNullOrWhiteSpace(parsed.PostalCode)
            ? region
            : (string.IsNullOrWhiteSpace(region) ? parsed.PostalCode : $"{region} {parsed.PostalCode}");

        return string.Join(", ",
            new[] { line1, line2, "Republic of Korea" }.Where(s => !string.IsNullOrWhiteSpace(s)));
    }

    private static string? FormatDetailToEnglish(string? detailAddress)
    {
        if (string.IsNullOrWhiteSpace(detailAddress))
        {
            return null;
        }

        var result = detailAddress.Trim();
        result = KorBasementFloorRegex().Replace(result, "B$1");
        result = KorFloorRegex().Replace(result, "$1F");
        result = KorDongRegex().Replace(result, "Bldg. $1");
        result = KorHoRegex().Replace(result, "#$1");
        result = MultiSpaceRegex().Replace(result, " ").Trim();
        return result;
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

    [GeneratedRegex(@"지하\s*(\d+)\s*층", RegexOptions.Compiled)]
    private static partial Regex KorBasementFloorRegex();

    [GeneratedRegex(@"B?(\d+)\s*층", RegexOptions.Compiled)]
    private static partial Regex KorFloorRegex();

    [GeneratedRegex(@"제?(\d+)\s*동", RegexOptions.Compiled)]
    private static partial Regex KorDongRegex();

    [GeneratedRegex(@"제?(\d+)\s*호", RegexOptions.Compiled)]
    private static partial Regex KorHoRegex();

    #endregion
}
