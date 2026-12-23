namespace AddressForKoreaAPI.Model;

public sealed record StandardParsedAddress(
    string? RawInput,
    string? Sido,
    string? Sigungu,
    string? RoadName,
    bool IsUnderground,
    int? BuildingMainNo,
    int? BuildingSubNo,
    string? DetailAddress,
    string? ReferenceNote,
    bool IsEnglish = false,
    string? PostalCode = null,
    string? FullAddress = null
);
