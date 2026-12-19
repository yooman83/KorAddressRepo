using AddressForKoreaAPI.BusinessService;
using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Helper;
using AddressForKoreaAPI.Model;
using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.AspNetCore.Mvc;

namespace AddressForKoreaAPI;

[ApiController]
[Route("api/[controller]")]
public sealed class ConversionController(
    IConfiguration configuration,
    IKoreanAddressStandardizer koreanStandardizer,
    IEnglishAddressStandardizer englishStandardizer,
    IConversionBusinessService conversionBusinessService) : ControllerBase
{
    private readonly string _connectionString =
        configuration.GetConnectionString("TestDB")
        ?? EnglishAddressConverter.DefaultConnectionString;

    //[HttpGet]
    //public ActionResult<StandardizedEnglishAddress> ConvertGet([FromQuery] string? address)
    //    => ConvertAddress(address);

    //[HttpPost]
    //public ActionResult<StandardizedEnglishAddress> ConvertPost([FromBody] ConvertAddressRequest? request)
    //    => ConvertAddress(request?.RawAddress);

    [HttpPost("korean-standard")]
    public ActionResult<StandardResponse> ConvertToKoreanStandard([FromBody] ConvertAddressRequest? request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request?.RawAddress) && request?.ParsedAddress is null)
            {
                throw new ArgumentException("Address or ParsedAddress is required.");
            }

            if (!string.IsNullOrWhiteSpace(request.RawAddress) && request.ParsedAddress is not null)
            {
                throw new ArgumentException("Address and ParsedAddress cannot both be provided.");
            }

            Language language = Utils.FindLanguage(request);
            if(language == Language.Unknown)
            {
                throw new ArgumentException("Unable to determine the language of the address.");
            }

            var response = conversionBusinessService.ConvertToKoreanStandard(request, language);
            
            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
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

    [HttpPost("english-standard")]
    public ActionResult<StandardResponse> ConvertToEnglishStandard([FromBody] ConvertAddressRequest? request)
    {
        if (string.IsNullOrWhiteSpace(request?.RawAddress))
        {
            return BadRequest(new { error = "Address is required." });
        }

        var parsed = englishStandardizer.Parse(request.RawAddress);
        return Ok(new StandardResponse { ParsedAddress = parsed });
    }

    private ActionResult<StandardizedEnglishAddress> ConvertAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return BadRequest(new { error = "Address is required." });
        }

        var parsed = koreanStandardizer.Parse(address);
        var english = parsed.ToEnglishLines(_connectionString);

        if (english is null)
        {
            return NotFound(new
            {
                error = "Matching Korean road-name address was not found in TestDB.",
                parsed
            });
        }

        return Ok(english);
    }
}
