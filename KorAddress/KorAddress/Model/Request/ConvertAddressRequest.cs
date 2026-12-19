namespace AddressForKoreaAPI.Model.Request;

public sealed record ConvertAddressRequest(
    string? RawAddress,
    ParsedAddress? ParsedAddress = null
);
