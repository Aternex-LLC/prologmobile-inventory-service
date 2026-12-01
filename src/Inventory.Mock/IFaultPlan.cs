namespace Inventory.Mock;

internal interface IFaultPlan
{
    bool ShouldFail(int page);
}
