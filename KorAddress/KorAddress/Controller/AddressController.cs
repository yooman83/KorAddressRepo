using AddressForKoreaAPI.Manager;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;
using Microsoft.AspNetCore.Mvc;

namespace AddressForKoreaAPI;

[ApiController]
[Route("api/[controller]")]
public sealed class AddressController(
    IConfiguration configuration,
    IKoreanAddressStandardizer addressParser) : ControllerBase
{
    private readonly string _connectionString =
        configuration.GetConnectionString("TestDB")
        ?? EnglishAddressConverter.DefaultConnectionString;

    [HttpGet("convert")]
    public ActionResult<StandardizedEnglishAddress> ConvertGet([FromQuery] string? address)
        => ConvertAddress(address);

    [HttpPost("convert")]
    public ActionResult<StandardizedEnglishAddress> ConvertPost([FromBody] ConvertAddressRequest? request)
        => ConvertAddress(request?.RawAddress);

    private ActionResult<StandardizedEnglishAddress> ConvertAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return BadRequest(new { error = "Address is required." });
        }

        var parsed = addressParser.Parse(address);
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
