using AddressForKoreaAPI.Model;
using AddressForKoreaAPI.Model.Enum;

namespace AddressForKoreaAPI.Model.Response
{
    public sealed record PreShipmentValidationResult(
        bool IsShipReady,
        MatchStatus MatchStatus,
        string? SuppliedPostalCode,
        string? NormalizedPostalCode,
        string? ExtractedDetailAddress,
        CanonicalAddress? Canonical,
        IReadOnlyList<ValidationIssue> Issues
    );
}
