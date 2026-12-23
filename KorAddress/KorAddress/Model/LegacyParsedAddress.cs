namespace AddressForKoreaAPI.Model;

public sealed record LegacyParsedAddress(
    string? RawInput,
    string? Sido,
    string? Sigungu,
    string? LegalEmdName,
    string? LegalRiName,
    bool IsMountain,
    int? JibunMainNo,
    int? JibunSubNo,
    string? DetailAddress,
    string? ReferenceNote,
    bool IsEnglish = false,
    string? PostalCode = null,
    string? FullAddress = null
);
