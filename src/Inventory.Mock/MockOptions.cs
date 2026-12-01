using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Inventory.Mock;

internal sealed class MockOptions
{
    public const string SectionName = "Mock";

    [Required]
    [RegularExpression(@"\A[^\r\n]*\z")]
    public string ApiKey { get; set; } = "";

    [Required]
    [RegularExpression(@"^[A-Za-z0-9!#$%&'*+.^_`|~-]+$")]
    public string ApiKeyHeader { get; set; } = "X-Api-Key";

    [Range(0, 1000000)]
    public int RecordCount { get; set; } = 157;

    [ValidFaultPages]
    public string FailPages { get; set; } = "";

    [ValidFaultPages]
    public string FailOncePages { get; set; } = "";

    public static bool ValidFaultPages(string pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        return string.IsNullOrWhiteSpace(pages) || SplitFaultPages(pages, StringSplitOptions.None).All(ValidFaultPage);
    }

    internal static bool ValidFaultPage(string part)
    {
        try
        {
            var number = ParseFaultPage(part);
            return number > 0 && part.Trim() == number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    internal static int ParseFaultPage(string part) => int.Parse(part, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture);

    internal static IReadOnlyList<string> SplitFaultPages(string pages, StringSplitOptions options)
    {
        ArgumentNullException.ThrowIfNull(pages);
        return Array.AsReadOnly(pages.Split(',', options | StringSplitOptions.TrimEntries));
    }
}
