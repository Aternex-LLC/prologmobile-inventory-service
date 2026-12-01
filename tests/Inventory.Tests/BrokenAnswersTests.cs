using System.Net;
using System.Net.Http.Headers;
using Inventory.Tests;

namespace Inventory.Tests;

public sealed class BrokenAnswersTests
{
    [Fact]
    public async Task Broken_answer_responses_are_owned_and_disposed_by_the_consumerAsync()
    {
        foreach (var answer in new[] { BrokenAnswers.Charset("{}", "utf-8"), BrokenAnswers.MediaType("{}", "text/plain") })
        {
            using var response = await answer(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            response.Content.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => response.Content.ReadAsStringAsync());
        }
    }
}
