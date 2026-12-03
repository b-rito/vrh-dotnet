using System.Text.RegularExpressions;
using Microsoft.Extensions.Primitives;

namespace Vrh;

internal static partial class ResponseHeaderParser
{
    private const int MaximumHeaderCount = 50;
    private const int MaximumNameLength = 256;
    private const int MaximumValueLength = 4096;

    private static readonly HashSet<string> ReservedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Cache-Control",
        "Connection",
        "Content-Length",
        "Date",
        "Keep-Alive",
        "Server",
        "Trailer",
        "Transfer-Encoding",
        "Upgrade",
        "X-App"
    };

    public static HeaderParseResult Parse(StringValues values)
    {
        if (values.Count > MaximumHeaderCount)
        {
            return HeaderParseResult.Failure(
                $"A maximum of {MaximumHeaderCount} additional headers is allowed.");
        }

        var headers = new List<ResponseHeader>(values.Count);

        foreach (var input in values)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return HeaderParseResult.Failure(
                    "Each header must use the format ?header=Name:Value.");
            }

            var separatorIndex = input.IndexOf(':');
            if (separatorIndex <= 0)
            {
                return HeaderParseResult.Failure(
                    $"Invalid header '{input}'. Expected the format Name:Value.");
            }

            var name = input[..separatorIndex].Trim();
            var value = input[(separatorIndex + 1)..].Trim();

            if (name.Length > MaximumNameLength || !HeaderNameRegex().IsMatch(name))
            {
                return HeaderParseResult.Failure($"Invalid response header name '{name}'.");
            }

            if (ReservedHeaders.Contains(name))
            {
                return HeaderParseResult.Failure(
                    $"The response header '{name}' is managed by the server and cannot be changed.");
            }

            if (value.Length > MaximumValueLength ||
                value.Contains('\r', StringComparison.Ordinal) ||
                value.Contains('\n', StringComparison.Ordinal) ||
                value.Contains('\0', StringComparison.Ordinal))
            {
                return HeaderParseResult.Failure(
                    $"Invalid value for response header '{name}'.");
            }

            headers.Add(new ResponseHeader(name, value));
        }

        return HeaderParseResult.Success(headers);
    }

    [GeneratedRegex(@"^[!#$%&'*+\-.^_`|~0-9A-Za-z]+$", RegexOptions.CultureInvariant)]
    private static partial Regex HeaderNameRegex();
}

internal sealed record ResponseHeader(string Name, string Value);

internal sealed record HeaderParseResult(
    bool IsValid,
    IReadOnlyList<ResponseHeader> Headers,
    string? Error)
{
    public static HeaderParseResult Success(IReadOnlyList<ResponseHeader> headers) =>
        new(true, headers, null);

    public static HeaderParseResult Failure(string error) =>
        new(false, [], error);
}
