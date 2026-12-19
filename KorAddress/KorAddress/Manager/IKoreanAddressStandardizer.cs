using AddressForKoreaAPI.Model;

namespace AddressForKoreaAPI.Manager;

public interface IKoreanAddressStandardizer
{
    ParsedAddress Parse(string rawAddress);
}
