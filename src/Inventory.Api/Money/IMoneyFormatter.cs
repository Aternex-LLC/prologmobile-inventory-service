namespace Inventory.Api;

internal interface IMoneyFormatter
{
    string Display(decimal amount);
}
