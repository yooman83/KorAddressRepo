using AddressForKoreaAPI.Model.Enum;
using AddressForKoreaAPI.Model.Request;
using AddressForKoreaAPI.Model.Response;

namespace AddressForKoreaAPI.BusinessService;

public interface IConversionBusinessService
{
    StandardResponse ConvertToKoreanStandard(ConvertAddressRequest? request, Language language);
}
