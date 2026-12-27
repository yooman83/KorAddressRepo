using AddressForKoreaAPI.Model.Enum;

namespace AddressForKoreaAPI.Model
{
    public sealed record ValidationIssue(
        ValidationIssueCode Code,
        string Severity,
        string Message
    );
}
