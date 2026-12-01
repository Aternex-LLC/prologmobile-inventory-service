namespace Inventory.Tests;

internal sealed class ScriptedHandler : HttpMessageHandler
{
    private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> _answers;

    public ScriptedHandler(params Func<CancellationToken, Task<HttpResponseMessage>>[] answers)
    {
        _answers = new Queue<Func<CancellationToken, Task<HttpResponseMessage>>>(answers);
    }

    public List<HttpRequestMessage> Requests { get; } = [];

    public int Used => Requests.Count;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add(request);
        return _answers.Dequeue()(cancellationToken);
    }
}
