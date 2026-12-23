namespace AddressForKoreaAPI.Model.Request;

public sealed record ConvertAddressRequest(
    string? RawAddress = null,
    StandardParsedAddress? ParsedAddress = null,
    LegacyParsedAddress? LegacyParsedAddress = null
);
