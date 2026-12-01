using Inventory.Api.Common;

namespace Inventory.Api;

internal sealed class UsdFormatter : IMoneyFormatter
{
    public string Display(decimal amount) => amount.AsFormattedUsd(new[] { amount }.MoneyPlaces());
}
