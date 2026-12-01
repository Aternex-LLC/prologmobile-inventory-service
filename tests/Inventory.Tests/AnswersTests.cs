using System.Net;
using System.Net.Http.Json;
using System.Text;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class AnswersTests
{
    [Fact]
    public async Task Answer_responses_are_owned_and_disposed_by_the_consumerAsync()
    {
        foreach (var answer in new[] { Answers.Json(Sample.Page(1, 1, 0, 0)), Answers.JsonText("{}"), Answers.Status(HttpStatusCode.OK) })
        {
            using var response = await answer(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Hang_observes_caller_cancellation_with_a_boundAsync()
    {
        using var cancel = new CancellationTokenSource();
        var pending = Answers.Hang()(cancel.Token);
        await cancel.CancelAsync().WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.ThrowsAsync<TaskCanceledException>(() => pending.WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
