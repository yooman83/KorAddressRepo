namespace AddressForKoreaAPI.Model.Request
{
    public sealed record ValidateAddressRequest(
        string Address,
        string? PostalCode = null
    );
}
