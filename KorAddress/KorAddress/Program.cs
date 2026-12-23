using AddressForKoreaAPI.BusinessService;
using AddressForKoreaAPI.Manager;

namespace AddressForKoreaAPI;

public partial class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddSingleton<IKoreanStandardAddressManager, KoreanStandardAddressManager>();
        builder.Services.AddSingleton<IEnglishStandardAddressManager, EnglishStandardAddressManager>();
        builder.Services.AddSingleton<IKoreanLegacyAddressManager, KoreanLegacyAddressManager>();
        builder.Services.AddSingleton<IEnglishLegacyAddressManager, EnglishLegacyAddressManager>();
        builder.Services.AddScoped<IConversionBusinessService, ConversionBusinessService>();
        builder.Services.AddScoped<IPreShipmentValidator, PreShipmentValidator>();

        var app = builder.Build();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        app.MapControllers();

        app.Run();
    }
}
