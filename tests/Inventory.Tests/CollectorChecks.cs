using System.ComponentModel.DataAnnotations;
using Inventory.Api;

namespace Inventory.Tests;

internal static class CollectorChecks
{
    public static bool IsValid(CollectorOptions? options)
    {
        if (options is null)
        {
            return false;
        }

        return System.ComponentModel.DataAnnotations.Validator.TryValidateObject(options, new System.ComponentModel.DataAnnotations.ValidationContext(options), null, true);
    }
}
