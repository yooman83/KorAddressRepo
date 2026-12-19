using System.Text.Json.Serialization;

namespace AddressForKoreaAPI.Model.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum MatchStatus
{
    Exact,
    MatchedWithWarnings,
    InvalidInput,
    Unparsed,
    NotFound,
    Ambiguous
}
