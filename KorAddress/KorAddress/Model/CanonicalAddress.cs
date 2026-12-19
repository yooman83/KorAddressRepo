namespace AddressForKoreaAPI.Model
{
    public sealed record CanonicalAddress(
        string BuildingManagementNo,
        string PostalCode,
        string Sido,
        string Sigungu,
        string RoadName,
        int BuildingMainNo,
        int BuildingSubNo,
        string? BuildingName,
        string RoadAddressKo,
        string RoadAddressEn
    );
}
