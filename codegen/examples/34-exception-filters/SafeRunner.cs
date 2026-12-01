namespace Examples.Exceptions;

public static class SafeRunner
{
    public static async Task<bool> TryRunAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        try
        {
            await work(cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is TimeoutException or IOException)
        {
            return false;
        }
        finally
        {
            GC.KeepAlive(work);
        }
    }
}
