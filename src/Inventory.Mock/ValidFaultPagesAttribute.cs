using System.ComponentModel.DataAnnotations;

namespace Inventory.Mock;

internal sealed class ValidFaultPagesAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is string pages && MockOptions.ValidFaultPages(pages);
}
