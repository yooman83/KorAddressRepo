using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;

namespace AddressForKoreaAPI.BusinessService;

public interface IConversionBusinessService
{
    StandardResponse ConvertToKoreanStandard(ConvertAddressRequest? request, Language language);
    StandardResponse ConvertToEnglishStandard(ConvertAddressRequest? request, Language language);
    LegacyResponse ConvertToKoreanLegacy(ConvertAddressRequest? request, Language language);
    LegacyResponse ConvertToEnglishLegacy(ConvertAddressRequest? request, Language language);
}
