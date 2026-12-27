using System.Data;
using System.Text.RegularExpressions;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Response;
using Microsoft.Data.SqlClient;

namespace AddressForKoreaAPI.Manager;

public sealed partial class PreShipmentValidator : IPreShipmentValidator
{
    private readonly string _connectionString;
    private readonly IKoreanStandardAddressManager _koreanStandardizer;
    private readonly IEnglishStandardAddressManager _englishStandardizer;
    private readonly IKoreanLegacyAddressManager _koreanLegacyManager;
    private readonly IEnglishLegacyAddressManager _englishLegacyManager;

    public PreShipmentValidator(
        IConfiguration configuration,
        IKoreanStandardAddressManager koreanStandardizer,
        IEnglishStandardAddressManager englishStandardizer,
        IKoreanLegacyAddressManager koreanLegacyManager,
        IEnglishLegacyAddressManager englishLegacyManager)
    {
        _connectionString = configuration.GetConnectionString("KorAddressDB")
            ?? Utils.DefaultConnectionString;
        _koreanStandardizer = koreanStandardizer;
        _englishStandardizer = englishStandardizer;
        _koreanLegacyManager = koreanLegacyManager;
        _englishLegacyManager = englishLegacyManager;
    }

    #region Public Method

    public async Task<PreShipmentValidationResult> ValidateAsync(
        string? rawAddress,
        string? suppliedPostalCode = null,
        CancellationToken cancellationToken = default)
    {
        var issues = new List<ValidationIssue>();
        var normalizedSuppliedPostal = NormalizePostalCode(suppliedPostalCode);

        if (!string.IsNullOrWhiteSpace(suppliedPostalCode) && normalizedSuppliedPostal is null)
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.INVALID_POSTAL_CODE,
                "Warning",
                $"Supplied postal code '{suppliedPostalCode.Trim()}' is not a valid 5-digit Korean postal code. Use normalizedPostalCode for shipping if the address matched."));
        }

        if (string.IsNullOrWhiteSpace(rawAddress))
        {
            issues.Add(new ValidationIssue(ValidationIssueCode.EMPTY_ADDRESS, "Error", "Address is required."));
            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.InvalidInput,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: null,
                Canonical: null,
                Issues: issues);
        }

        var isEnglishInput = Utils.FindLanguage(rawAddress) == Language.Eng;
        var addressType = Utils.FindAddressType(rawAddress);

        if (addressType == AddressType.OldJibunAddr)
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.LEGACY_JIBUN_ADDRESS_FOUND,
                "Warning",
                "Legacy jibun address detected; road-name address is recommended."));

            return await ValidateLegacyJibunAsync(
                rawAddress,
                isEnglishInput,
                suppliedPostalCode,
                normalizedSuppliedPostal,
                _connectionString,
                issues,
                cancellationToken);
        }

        var connStr = _connectionString;

        if (isEnglishInput)
        {
            return await ValidateEnglishAsync(
                rawAddress,
                suppliedPostalCode,
                normalizedSuppliedPostal,
                connStr,
                issues,
                cancellationToken);
        }

        return await ValidateKoreanAsync(
            rawAddress,
            suppliedPostalCode,
            normalizedSuppliedPostal,
            connStr,
            issues,
            cancellationToken);
    }

    #endregion

    #region Private Method

    private async Task<PreShipmentValidationResult> ValidateLegacyJibunAsync(
        string rawAddress,
        bool isEnglishInput,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        string connStr,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        StandardParsedAddress? converted;
        string? extractedDetail;

        if (isEnglishInput)
        {
            var legacy = _englishLegacyManager.Parse(rawAddress);
            extractedDetail = legacy.DetailAddress;
            converted = _englishStandardizer.ConvertToStandard(legacy);
        }
        else
        {
            var legacy = _koreanLegacyManager.Parse(rawAddress);
            extractedDetail = legacy.DetailAddress;
            converted = _koreanStandardizer.ConvertToStandard(legacy);
        }

        if (converted is null || string.IsNullOrWhiteSpace(converted.RoadName) || converted.BuildingMainNo is null)
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.ADDRESS_NOT_FOUND,
                "Error",
                "Matching road-name address for the legacy jibun input was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records)."));

            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.NotFound,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: extractedDetail,
                Canonical: null,
                Issues: issues);
        }

        if (isEnglishInput)
        {
            return await ValidateEnglishParsedAsync(
                converted,
                suppliedPostalCode,
                normalizedSuppliedPostal,
                connStr,
                issues,
                cancellationToken);
        }

        return await ValidateKoreanParsedAsync(
            converted,
            suppliedPostalCode,
            normalizedSuppliedPostal,
            connStr,
            issues,
            cancellationToken);
    }

    private async Task<PreShipmentValidationResult> ValidateKoreanAsync(
        string rawAddress,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        string connStr,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        var parsed = _koreanStandardizer.Parse(rawAddress);
        return await ValidateKoreanParsedAsync(
            parsed,
            suppliedPostalCode,
            normalizedSuppliedPostal,
            connStr,
            issues,
            cancellationToken);
    }

    private async Task<PreShipmentValidationResult> ValidateKoreanParsedAsync(
        StandardParsedAddress parsed,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        string connStr,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(parsed.RoadName) || parsed.BuildingMainNo is null)
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.ROAD_ADDRESS_NOT_PARSED,
                "Error",
                "Could not parse a Korean road name and building number from the input."));

            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.Unparsed,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: parsed.DetailAddress,
                Canonical: null,
                Issues: issues);
        }

        const string sql = """
            SELECT TOP (2)
                k.RoadAddrMgmtNo,
                k.PostalCode,
                k.SidoName,
                k.SigunguName,
                k.RoadName,
                k.UndergroundYn,
                k.BuildingMainNo,
                k.BuildingSubNo,
                k.ApartmentYn,
                k.RegistryBldgName,
                k.SigunguBldgName,
                e.SidoNameEng,
                e.SigunguNameEng,
                e.RoadNameEng
            FROM dbo.RoadAddress_Kor AS k
            LEFT JOIN dbo.RoadAddress_Eng AS e
                ON k.RoadAddrMgmtNo = e.RoadAddrMgmtNo
            WHERE k.RoadName = @RoadName
              AND k.BuildingMainNo = @BuildingMainNo
              AND k.BuildingSubNo = @BuildingSubNo
              AND k.UndergroundYn = @UndergroundYn
              AND (@Sido IS NULL OR k.SidoName = @Sido)
              AND (@Sigungu IS NULL OR k.SigunguName = @Sigungu);
            """;

        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@RoadName", parsed.RoadName);
        cmd.Parameters.AddWithValue("@BuildingMainNo", parsed.BuildingMainNo.Value);
        cmd.Parameters.AddWithValue("@BuildingSubNo", parsed.BuildingSubNo ?? 0);
        cmd.Parameters.AddWithValue("@UndergroundYn", parsed.IsUnderground ? "1" : "0");
        cmd.Parameters.AddWithValue("@Sido", (object?)parsed.Sido ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Sigungu", (object?)parsed.Sigungu ?? DBNull.Value);

        return await ExecuteAndBuildResultAsync(
            cmd,
            useEnglishCanonical: false,
            extractedDetailAddress: parsed.DetailAddress,
            suppliedPostalCode: suppliedPostalCode,
            normalizedSuppliedPostal: normalizedSuppliedPostal,
            issues: issues,
            cancellationToken: cancellationToken);
    }

    private async Task<PreShipmentValidationResult> ValidateEnglishAsync(
        string rawAddress,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        string connStr,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        var parsed = _englishStandardizer.Parse(rawAddress);
        return await ValidateEnglishParsedAsync(
            parsed,
            suppliedPostalCode,
            normalizedSuppliedPostal,
            connStr,
            issues,
            cancellationToken);
    }

    private async Task<PreShipmentValidationResult> ValidateEnglishParsedAsync(
        StandardParsedAddress parsed,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        string connStr,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(parsed.RoadName) || parsed.BuildingMainNo is null)
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.ROAD_ADDRESS_NOT_PARSED,
                "Error",
                "Could not parse an English Korean road name and building number from the input."));

            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.Unparsed,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: parsed.DetailAddress,
                Canonical: null,
                Issues: issues);
        }

        var effectiveSuppliedPostal = suppliedPostalCode ?? parsed.PostalCode;
        var effectiveNormalizedSuppliedPostal = normalizedSuppliedPostal ?? parsed.PostalCode;

        const string sql = """
            SELECT TOP (2)
                e.RoadAddrMgmtNo,
                e.PostalCode,
                k.SidoName,
                k.SigunguName,
                k.RoadName,
                e.UndergroundYn,
                e.BuildingMainNo,
                e.BuildingSubNo,
                k.ApartmentYn,
                k.RegistryBldgName,
                k.SigunguBldgName,
                e.SidoNameEng,
                e.SigunguNameEng,
                e.RoadNameEng
            FROM dbo.RoadAddress_Eng AS e
            LEFT JOIN dbo.RoadAddress_Kor AS k
                ON e.RoadAddrMgmtNo = k.RoadAddrMgmtNo
            WHERE e.RoadNameEng = @RoadNameEng
              AND e.BuildingMainNo = @BuildingMainNo
              AND e.BuildingSubNo = @BuildingSubNo
              AND e.UndergroundYn = @UndergroundYn
              AND (@SidoEng IS NULL OR e.SidoNameEng = @SidoEng)
              AND (@SigunguEng IS NULL
                   OR e.SigunguNameEng = @SigunguEng
                   OR e.SigunguNameEng LIKE @SigunguEng + ', %')
            OPTION (RECOMPILE);
            """;

        await using var conn = new SqlConnection(connStr);
        await conn.OpenAsync(cancellationToken);

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@RoadNameEng", SqlDbType.VarChar, 80).Value = parsed.RoadName;
        cmd.Parameters.Add("@BuildingMainNo", SqlDbType.Int).Value = parsed.BuildingMainNo.Value;
        cmd.Parameters.Add("@BuildingSubNo", SqlDbType.Int).Value = parsed.BuildingSubNo ?? 0;
        cmd.Parameters.Add("@UndergroundYn", SqlDbType.Char, 1).Value = parsed.IsUnderground ? "1" : "0";
        cmd.Parameters.Add("@SidoEng", SqlDbType.VarChar, 40).Value = (object?)parsed.Sido ?? DBNull.Value;
        cmd.Parameters.Add("@SigunguEng", SqlDbType.VarChar, 40).Value = (object?)parsed.Sigungu ?? DBNull.Value;

        return await ExecuteAndBuildResultAsync(
            cmd,
            useEnglishCanonical: true,
            extractedDetailAddress: parsed.DetailAddress,
            suppliedPostalCode: effectiveSuppliedPostal,
            normalizedSuppliedPostal: effectiveNormalizedSuppliedPostal,
            issues: issues,
            cancellationToken: cancellationToken);
    }

    private static async Task<PreShipmentValidationResult> ExecuteAndBuildResultAsync(
        SqlCommand cmd,
        bool useEnglishCanonical,
        string? extractedDetailAddress,
        string? suppliedPostalCode,
        string? normalizedSuppliedPostal,
        List<ValidationIssue> issues,
        CancellationToken cancellationToken)
    {
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.ADDRESS_NOT_FOUND,
                "Error",
                "Matching road-name address was not found in the official South Korea address dataset (2026-11, 4,468,421 road-name records)."));

            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.NotFound,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: extractedDetailAddress,
                Canonical: null,
                Issues: issues);
        }

        var mgmtNo = reader.GetString(0).Trim();
        var postalCode = reader.IsDBNull(1) ? string.Empty : reader.GetString(1).Trim();
        var sidoKo = reader.IsDBNull(2) ? string.Empty : reader.GetString(2).Trim();
        var sigunguKo = reader.IsDBNull(3) ? string.Empty : reader.GetString(3).Trim();
        var roadNameKo = reader.IsDBNull(4) ? string.Empty : reader.GetString(4).Trim();
        var undergroundYn = reader.GetString(5).Trim();
        var mainNo = reader.GetInt32(6);
        var subNo = reader.GetInt32(7);
        var apartmentYn = reader.IsDBNull(8) ? "0" : reader.GetString(8).Trim();
        var registryBldgName = reader.IsDBNull(9) ? null : reader.GetString(9).Trim();
        var sigunguBldgName = reader.IsDBNull(10) ? null : reader.GetString(10).Trim();
        var sidoEng = reader.IsDBNull(11) ? string.Empty : reader.GetString(11).Trim();
        var sigunguEng = reader.IsDBNull(12) ? string.Empty : reader.GetString(12).Trim();
        var roadEng = reader.IsDBNull(13) ? string.Empty : reader.GetString(13).Trim();

        if (await reader.ReadAsync(cancellationToken))
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.AMBIGUOUS_MATCH,
                "Error",
                "Multiple addresses matched. Include Sido and Sigungu to disambiguate."));

            return new PreShipmentValidationResult(
                IsShipReady: false,
                MatchStatus: MatchStatus.Ambiguous,
                SuppliedPostalCode: suppliedPostalCode,
                NormalizedPostalCode: normalizedSuppliedPostal,
                ExtractedDetailAddress: extractedDetailAddress,
                Canonical: null,
                Issues: issues);
        }

        var bldgNoKo = subNo > 0 ? $"{mainNo}-{subNo}" : $"{mainNo}";
        if (undergroundYn == "1")
        {
            bldgNoKo = $"지하 {bldgNoKo}";
        }

        var roadAddressKo = string.Join(" ",
            new[] { sidoKo, sigunguKo, roadNameKo, bldgNoKo }.Where(s => !string.IsNullOrEmpty(s)));

        var bldgNoEn = subNo > 0 ? $"{mainNo}-{subNo}" : $"{mainNo}";
        if (undergroundYn == "1")
        {
            bldgNoEn = $"B{bldgNoEn}";
        }

        var roadAddressEn = string.IsNullOrEmpty(roadEng)
            ? string.Empty
            : $"{bldgNoEn} {roadEng}, {sigunguEng}, {sidoEng} {postalCode}".Trim();

        var buildingName = !string.IsNullOrWhiteSpace(sigunguBldgName)
            ? sigunguBldgName
            : (!string.IsNullOrWhiteSpace(registryBldgName) ? registryBldgName : null);

        var canonical = new CanonicalAddress(
            BuildingManagementNo: mgmtNo,
            PostalCode: postalCode,
            Sido: useEnglishCanonical ? sidoEng : sidoKo,
            Sigungu: useEnglishCanonical ? sigunguEng : sigunguKo,
            RoadName: useEnglishCanonical ? roadEng : roadNameKo,
            BuildingMainNo: mainNo,
            BuildingSubNo: subNo,
            BuildingName: buildingName,
            RoadAddressKo: roadAddressKo,
            RoadAddressEn: roadAddressEn);

        if (normalizedSuppliedPostal is not null &&
            !string.Equals(normalizedSuppliedPostal, postalCode, StringComparison.Ordinal))
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.POSTAL_CODE_MISMATCH,
                "Warning",
                $"Supplied postal code '{normalizedSuppliedPostal}' does not match canonical '{postalCode}'. Use normalizedPostalCode ('{postalCode}') for shipping."));
        }

        if (apartmentYn == "1" && string.IsNullOrWhiteSpace(extractedDetailAddress))
        {
            issues.Add(new ValidationIssue(
                ValidationIssueCode.MISSING_DETAIL_ADDRESS,
                "Warning",
                "Apartment building detected without unit/floor detail address."));
        }

        var hasErrors = issues.Any(i => string.Equals(i.Severity, "Error", StringComparison.OrdinalIgnoreCase));
        var matchStatus = issues.Count == 0 ? MatchStatus.Exact : MatchStatus.MatchedWithWarnings;

        return new PreShipmentValidationResult(
            IsShipReady: !hasErrors,
            MatchStatus: matchStatus,
            SuppliedPostalCode: suppliedPostalCode,
            NormalizedPostalCode: postalCode,
            ExtractedDetailAddress: extractedDetailAddress,
            Canonical: canonical,
            Issues: issues);
    }

    private static string? NormalizePostalCode(string? postalCode)
    {
        if (string.IsNullOrWhiteSpace(postalCode))
        {
            return null;
        }

        var trimmed = postalCode.Trim();
        return FiveDigitPostalRegex().IsMatch(trimmed) ? trimmed : null;
    }

    [GeneratedRegex(@"^\d{5}$", RegexOptions.Compiled)]
    private static partial Regex FiveDigitPostalRegex();

    #endregion
}
