using Inventory.Api;

namespace Inventory.Tests;

internal sealed class FakePageSource : IRecordPageSource
{
    private readonly Func<int, int, PageResult> _answer;

    public FakePageSource(Func<int, int, PageResult> answer)
    {
        _answer = answer;
    }

    public List<(int Page, int Size)> Requested { get; } = [];

    public List<CancellationToken> Tokens { get; } = [];

    public PageResult Answer(int page, int size) => _answer(page, size);

    public Task<PageResult> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        Requested.Add((page, pageSize));
        Tokens.Add(cancellationToken);
        return Task.FromResult(_answer(page, pageSize));
    }
}
