using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace Inventory.Api;

internal static partial class PageBodyReader
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, NumberHandling = JsonNumberHandling.Strict, RespectRequiredConstructorParameters = true, AllowDuplicateProperties = false };

    public static async Task<PageResult> AnswerAsync(HttpResponseMessage response, int page, ILogger logger, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(logger);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            return new CollectFailed(Problem.UpstreamStatus, page, 0, (int)response.StatusCode);
        }

        try
        {
            var body = await response.Content.ReadFromJsonAsync<RecordPageWire>(Json, cancellationToken);
            if (body is not null)
            {
                return body.ToResult();
            }
        }
        catch (JsonException error)
        {
            LogBadJson(logger, page, error.Message, error.Path, error.LineNumber, error.BytePositionInLine);
        }
        catch (Exception error) when (error is InvalidOperationException or NotSupportedException)
        {
            LogBadEncoding(logger, page, error.GetType().Name);
        }

        return new CollectFailed(Problem.BadBody, page, 0, (int)response.StatusCode);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid upstream JSON at page {Page}: {Message}; path {Path}, line {LineNumber}, byte {BytePositionInLine}")]
    private static partial void LogBadJson(ILogger logger, int page, string message, string? path, long? lineNumber, long? bytePositionInLine);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invalid upstream encoding at page {Page}: {ErrorType}")]
    private static partial void LogBadEncoding(ILogger logger, int page, string errorType);
}
