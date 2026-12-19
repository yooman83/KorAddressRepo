using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IEnglishAddressStandardizer
{
    ParsedAddress Parse(string rawAddress);
}
