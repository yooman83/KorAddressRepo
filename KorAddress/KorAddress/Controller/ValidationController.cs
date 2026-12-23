using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.AspNetCore.Mvc;

namespace AddressForKoreaAPI;

[ApiController]
[Route("api/[controller]")]
public sealed class ValidationController(IPreShipmentValidator validator) : ControllerBase
{
    #region Public Method

    [HttpGet("validate")]
    public Task<ActionResult<PreShipmentValidationResult>> ValidateGet(
        [FromQuery] string? address,
        [FromQuery] string? postalCode,
        CancellationToken cancellationToken)
        => ValidateAddressAsync(address, postalCode, cancellationToken);

    [HttpPost("validate")]
    public Task<ActionResult<PreShipmentValidationResult>> ValidatePost(
        [FromBody] ValidateAddressRequest? request,
        CancellationToken cancellationToken)
        => ValidateAddressAsync(request?.Address, request?.PostalCode, cancellationToken);

    #endregion

    #region Private Method

    private async Task<ActionResult<PreShipmentValidationResult>> ValidateAddressAsync(
        string? address,
        string? postalCode,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(
            address,
            postalCode,
            cancellationToken);

        if (result.MatchStatus == MatchStatus.InvalidInput)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    #endregion
}
