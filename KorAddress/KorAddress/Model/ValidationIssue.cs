namespace AddressForKoreaAPI.Model
{
    public sealed record ValidationIssue(
        string Code,
        string Severity,
        string Message
    );
}
