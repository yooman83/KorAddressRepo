using System.Text.Json.Serialization;

namespace AddressForKoreaAPI.Model.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ValidationIssueCode
{
    INVALID_POSTAL_CODE,
    EMPTY_ADDRESS,
    ROAD_ADDRESS_NOT_PARSED,
    ADDRESS_NOT_FOUND,
    AMBIGUOUS_MATCH,
    POSTAL_CODE_MISMATCH,
    MISSING_DETAIL_ADDRESS,
    LEGACY_JIBUN_ADDRESS_FOUND
}
