using System.Text.Json.Serialization;

namespace AddressForKoreaAPI.Model.Enum;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AddressType
{
    NewRoadNameAddr,
    OldJibunAddr,
    Unknown
}
