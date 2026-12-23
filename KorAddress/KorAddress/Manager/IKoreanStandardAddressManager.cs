using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IKoreanStandardAddressManager
{
    StandardParsedAddress Parse(string rawAddress);
    StandardParsedAddress? ConvertToStandard(LegacyParsedAddress oldParsed);
}
