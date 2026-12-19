using System.Text.Json.Serialization;

namespace AddressForKoreaAPI.Model.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Language
{
    Kor,
    Eng,
    Unknown
}
