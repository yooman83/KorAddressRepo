using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Model.Enum;
using Microsoft.Extensions.Configuration;

namespace KorAddress.Test;

public class PreShipmentValidatorTests
{
    private readonly IPreShipmentValidator _validator =
        new PreShipmentValidator(
            new ConfigurationBuilder().Build(),
            new KoreanStandardAddressManager(),
            new EnglishStandardAddressManager(),
            new KoreanLegacyAddressManager(),
            new EnglishLegacyAddressManager());

    [Fact]
    public async Task ValidateAsync_EmptyAddress_ReturnsInvalidInput()
    {
        var result = await _validator.ValidateAsync("   ");

        Assert.False(result.IsShipReady);
        Assert.Equal(MatchStatus.InvalidInput, result.MatchStatus);
        Assert.Contains(result.Issues, i => i.Code == ValidationIssueCode.EMPTY_ADDRESS);
    }

    [Fact]
    public async Task ValidateAsync_UnparsedAddress_ReturnsUnparsed()
    {
        var result = await _validator.ValidateAsync("서울특별시 강남구 역삼동 735-5");

        Assert.False(result.IsShipReady);
        Assert.Equal(MatchStatus.Unparsed, result.MatchStatus);
        Assert.Contains(result.Issues, i => i.Code == ValidationIssueCode.ROAD_ADDRESS_NOT_PARSED);
    }

    [Fact]
    public async Task ValidateAsync_KoreanAddress_ReturnsKoreanCanonicalWithBothFormats()
    {
        var result = await _validator.ValidateAsync(
            "서울특별시 강남구 테헤란로 152, 10층 (역삼동, 강남파이낸스센터)",
            suppliedPostalCode: "06236");

        Assert.True(result.IsShipReady);
        Assert.Equal(MatchStatus.Exact, result.MatchStatus);
        Assert.NotNull(result.Canonical);
        Assert.Equal("서울특별시", result.Canonical.Sido);
        Assert.Equal("강남구", result.Canonical.Sigungu);
        Assert.Equal("테헤란로", result.Canonical.RoadName);
        Assert.Equal("서울특별시 강남구 테헤란로 152", result.Canonical.RoadAddressKo);
        Assert.Equal("152 Teheran-ro, Gangnam-gu, Seoul 06236", result.Canonical.RoadAddressEn);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public async Task ValidateAsync_EnglishAddress_ReturnsEnglishCanonicalWithBothFormats()
    {
        var result = await _validator.ValidateAsync(
            "10F, 152 Teheran-ro, Gangnam-gu, Seoul 06236, Republic of Korea");

        Assert.True(result.IsShipReady);
        Assert.Equal(MatchStatus.Exact, result.MatchStatus);
        Assert.NotNull(result.Canonical);
        Assert.Equal("Seoul", result.Canonical.Sido);
        Assert.Equal("Gangnam-gu", result.Canonical.Sigungu);
        Assert.Equal("Teheran-ro", result.Canonical.RoadName);
        Assert.Equal("서울특별시 강남구 테헤란로 152", result.Canonical.RoadAddressKo);
        Assert.Equal("152 Teheran-ro, Gangnam-gu, Seoul 06236", result.Canonical.RoadAddressEn);
    }

    [Fact]
    public async Task ValidateAsync_PostalMismatchAndMissingDetail_ReturnsMatchedWithWarnings()
    {
        var result = await _validator.ValidateAsync(
            "서울특별시 종로구 자하문로 96",
            suppliedPostalCode: "99999");

        Assert.True(result.IsShipReady);
        Assert.Equal(MatchStatus.MatchedWithWarnings, result.MatchStatus);
        Assert.Contains(result.Issues, i => i.Code == ValidationIssueCode.POSTAL_CODE_MISMATCH);
        Assert.Contains(result.Issues, i => i.Code == ValidationIssueCode.MISSING_DETAIL_ADDRESS);
    }
}
