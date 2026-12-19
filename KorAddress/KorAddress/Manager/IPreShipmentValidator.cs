using AddressForKoreaAPI.Model.Response;

namespace AddressForKoreaAPI.Manager;

public interface IPreShipmentValidator
{
    Task<PreShipmentValidationResult> ValidateAsync(
        string? rawAddress,
        string? suppliedPostalCode = null,
        CancellationToken cancellationToken = default);
}
