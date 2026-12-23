using AddressForKoreaAPI.Manager;

namespace KorAddress.Test;

public class KoreanStandardAddressManagerTests
{
    private readonly IKoreanStandardAddressManager _parser = new KoreanStandardAddressManager();

    [Fact]
    public void Parse_StandardRoadAddressWithDetailAndNote_ExtractsAllParts()
    {
        var result = _parser.Parse("서울특별시 강남구 테헤란로 152, 10층 (역삼동, 강남파이낸스센터)");

        Assert.Equal("서울특별시", result.Sido);
        Assert.Equal("강남구", result.Sigungu);
        Assert.Equal("테헤란로", result.RoadName);
        Assert.False(result.IsUnderground);
        Assert.Equal(152, result.BuildingMainNo);
        Assert.Null(result.BuildingSubNo);
        Assert.Equal("10층", result.DetailAddress);
        Assert.Equal("역삼동, 강남파이낸스센터", result.ReferenceNote);
    }

    [Fact]
    public void Parse_UndergroundAndSubNumber_ExtractsCorrectly()
    {
        var result = _parser.Parse("서울 종로구 자하문로36길 지하 16-14");

        Assert.Equal("서울특별시", result.Sido);
        Assert.Equal("종로구", result.Sigungu);
        Assert.Equal("자하문로36길", result.RoadName);
        Assert.True(result.IsUnderground);
        Assert.Equal(16, result.BuildingMainNo);
        Assert.Equal(14, result.BuildingSubNo);
    }

    [Fact]
    public void Parse_JibunAddress_LeavesRoadNameNull()
    {
        var result = _parser.Parse("서울특별시 강남구 역삼동 735-5");

        Assert.Equal("서울특별시", result.Sido);
        Assert.Equal("강남구", result.Sigungu);
        Assert.Null(result.RoadName);
        Assert.Null(result.BuildingMainNo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyInput_ReturnsEmptyFields(string input)
    {
        var result = _parser.Parse(input);

        Assert.Null(result.Sido);
        Assert.Null(result.Sigungu);
        Assert.Null(result.RoadName);
        Assert.Null(result.BuildingMainNo);
    }
}
