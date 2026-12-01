namespace Inventory.Api;

internal static class MoneyServices
{
    public static IServiceCollection AddMoney(IServiceCollection services)
    {
        services.AddSingleton<IMoneyFormatter, UsdFormatter>();
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new MoneyJsonConverter()));
        return services;
    }
}
