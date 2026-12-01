namespace Examples.Exceptions;

public sealed class InventoryUnavailableException : Exception
{
    public const string SafeMessage = "The inventory could not be retrieved.";

    public InventoryUnavailableException()
        : base(SafeMessage)
    {
    }

    public InventoryUnavailableException(Exception innerException)
        : base(SafeMessage, innerException)
    {
    }
}
