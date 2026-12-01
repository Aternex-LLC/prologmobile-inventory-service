using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Inventory.Tests;

internal static class BrokenAnswers
{
    public static Func<CancellationToken, Task<HttpResponseMessage>> Charset(string body, string charset) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, MediaTypeHeaderValue.Parse($"application/json; charset={charset}")) });

    public static Func<CancellationToken, Task<HttpResponseMessage>> MediaType(string body, string mediaType) => token => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType) });
}
