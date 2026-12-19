namespace AddressForKoreaAPI.Model.Response;

public sealed record StandardizedEnglishAddress(
    string RoadAddrMgmtNo,
    string Line1,
    string Line2,
    string Line3,
    string PostalCode
)
{
    public string[] Lines => [Line1, Line2, Line3];
    public string SingleLine => $"{Line1}, {Line2}, {Line3}";
}
