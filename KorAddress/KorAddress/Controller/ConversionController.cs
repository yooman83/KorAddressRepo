using AddressForKoreaAPI.BusinessService;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.AspNetCore.Mvc;

namespace AddressForKoreaAPI;

[ApiController]
[Route("api/[controller]")]
public sealed class ConversionController(
    IConversionBusinessService conversionBusinessService) : ControllerBase
{
    #region Public Method

    [HttpPost("to-road-name/kor")]
    public ActionResult<StandardResponse> ConvertToKoreanStandard([FromBody] ConvertAddressRequest? request)
        => ExecuteConversion(request, conversionBusinessService.ConvertToKoreanStandard);

    [HttpPost("to-road-name/eng")]
    public ActionResult<StandardResponse> ConvertToEnglishStandard([FromBody] ConvertAddressRequest? request)
        => ExecuteConversion(request, conversionBusinessService.ConvertToEnglishStandard);

    [HttpPost("to-legacy-jibun/kor")]
    public ActionResult<LegacyResponse> ConvertToKoreanLegacy([FromBody] ConvertAddressRequest? request)
        => ExecuteConversion(request, conversionBusinessService.ConvertToKoreanLegacy);

    [HttpPost("to-legacy-jibun/eng")]
    public ActionResult<LegacyResponse> ConvertToEnglishLegacy([FromBody] ConvertAddressRequest? request)
        => ExecuteConversion(request, conversionBusinessService.ConvertToEnglishLegacy);

    #endregion

    #region Private Method

    private ActionResult<TResponse> ExecuteConversion<TResponse>(
        ConvertAddressRequest? request,
        Func<ConvertAddressRequest, Language, TResponse> convert)
    {
        try
        {
            var providedCount =
                (!string.IsNullOrWhiteSpace(request?.RawAddress) ? 1 : 0) +
                (request?.ParsedAddress is not null ? 1 : 0) +
                (request?.LegacyParsedAddress is not null ? 1 : 0);

            if (providedCount == 0)
            {
                throw new ArgumentException("One of RawAddress, ParsedAddress, or LegacyParsedAddress is required.");
            }

            if (providedCount > 1)
            {
                throw new ArgumentException("Only one of RawAddress, ParsedAddress, or LegacyParsedAddress can be provided.");
            }

            Language language = Utils.FindLanguage(request);
            if (language == Language.Unknown)
            {
                throw new ArgumentException("Unable to determine the language of the address.");
            }

            var response = convert(request!, language);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            var errorMessage = string.IsNullOrWhiteSpace(ex.Message)
                ? "An unexpected error occurred while converting the address."
                : ex.Message;

            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = errorMessage });
        }
    }

    #endregion
}
