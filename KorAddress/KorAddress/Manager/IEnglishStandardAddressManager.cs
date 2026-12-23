using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IEnglishStandardAddressManager
{
    StandardParsedAddress Parse(string rawAddress);
    StandardParsedAddress? ConvertToStandard(LegacyParsedAddress oldParsed);
}
