using Microsoft.AspNetCore.Mvc;

namespace KoreanAddress.API.Controller;

[ApiController]
[Route("api/[controller]")]
public sealed class AddressController(IConfiguration configuration) : ControllerBase
{
    private readonly string _connectionString =
        configuration.GetConnectionString("TestDB")
        ?? EnglishAddressConverter.DefaultConnectionString;

    [HttpGet("convert")]
    public ActionResult<StandardizedEnglishAddress> ConvertGet([FromQuery] string? address)
        => ConvertAddress(address);

    [HttpPost("convert")]
    public ActionResult<StandardizedEnglishAddress> ConvertPost([FromBody] ConvertAddressRequest? request)
        => ConvertAddress(request?.Address);

    private ActionResult<StandardizedEnglishAddress> ConvertAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return BadRequest(new { error = "Address is required." });
        }

        var parsed = KoreanAddressParser.Parse(address);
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

public sealed record ConvertAddressRequest(string Address);
