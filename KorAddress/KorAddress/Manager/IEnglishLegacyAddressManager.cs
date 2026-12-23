using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IEnglishLegacyAddressManager
{
    LegacyParsedAddress Parse(string rawAddress);
    LegacyParsedAddress? ConvertToLegacy(StandardParsedAddress newParsed);
}
