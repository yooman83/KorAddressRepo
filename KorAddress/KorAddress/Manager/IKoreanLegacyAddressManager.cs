using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IKoreanLegacyAddressManager
{
    LegacyParsedAddress Parse(string rawAddress);
    LegacyParsedAddress? ConvertToLegacy(StandardParsedAddress newParsed);
}
