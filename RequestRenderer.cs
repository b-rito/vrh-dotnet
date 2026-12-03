using System.Net;
using System.Text;

namespace Vrh;

internal static class RequestRenderer
{
    private const int LabelWidth = 15;
    private const int DetailWidth = 40;

    private const string Reset = "\e[0m";
    private const string Red = "\e[31m";
    private const string Green = "\e[32m";
    private const string Blue = "\e[34m";
    private const string Gray = "\e[90m";
    private const string Yellow = "\e[93m";

    public static async Task<string> RenderHtmlAsync(HttpRequest request)
    {
        var headers = GetHeaders(request);
        var (headerWidth, valueWidth) = GetColumnWidths(headers);
        var body = await GetPostBodyAsync(request);
        var output = new StringBuilder();

        output.Append(
            """
            <!DOCTYPE html>
            <html lang="en">
            <head>
                <meta charset="utf-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>View Request Headers</title>
                <style>
                    :root { color-scheme: dark; }
                    body { margin: 0; background: #000; color: #fff; }
                    main { box-sizing: border-box; min-height: 100vh; overflow-x: auto; padding: 2rem; }
                    pre { margin: 0; font: 14px/1.35 ui-monospace, SFMono-Regular, Menlo, Consolas, monospace; }
                    a, .blue { color: #55f; }
                    .red { color: #f55; }
                    .green { color: #5f5; }
                    .gray { color: #777; }
                    .yellow { color: #ff5; }
                    .white { color: #fff; }
                </style>
            </head>
            <body>
            <main><pre><code>
            """);

        output.AppendLine("""<span class="blue">            _</span>""");
        output.AppendLine("""<span class="red">__   __</span><span class="green">_ __</span><span class="blue">| |__         </span><span class="white">View Request Headers</span>""");
        output.AppendLine("""<span class="red">\ \ / /</span><span class="green">  __|</span><span class="blue"> _  \        </span><a href="https://github.com/b-rito/vrh-dotnet">https://github.com/b-rito/vrh-dotnet</a>""");
        output.AppendLine("""<span class="red"> \ V /</span><span class="green">| |  </span><span class="blue">| | | |</span>""");
        output.AppendLine("""<span class="red">  \_/ </span><span class="green">|_|  </span><span class="blue">|_| |_|</span>""");
        output.AppendLine();

        AppendHtmlInfoTable(output, request);
        AppendHtmlHeaderTable(output, headers, headerWidth, valueWidth);

        if (body is not null)
        {
            AppendHtmlPostBody(output, body, headerWidth + valueWidth + 3);
        }

        output.Append("</code></pre></main></body></html>");
        return output.ToString();
    }

    public static async Task<string> RenderTextAsync(HttpRequest request)
    {
        var headers = GetHeaders(request);
        var (headerWidth, valueWidth) = GetColumnWidths(headers);
        var body = await GetPostBodyAsync(request);
        var output = new StringBuilder();

        output.AppendLine($"{Blue}            _{Reset}");
        output.AppendLine($"{Red}__   __{Green}_ __{Blue}| |__         {Reset}View Request Headers");
        output.AppendLine($@"{Red}\ \ / /{Green}  __|{Blue} _  \        {Reset}https://github.com/b-rito/vrh-dotnet");
        output.AppendLine($@"{Red} \ V /{Green}| |  {Blue}| | | |{Reset}");
        output.AppendLine($@"{Red}  \_/{Green} |_|  {Blue}|_| |_|{Reset}");
        output.AppendLine();

        AppendTextInfoTable(output, request);
        AppendTextHeaderTable(output, headers, headerWidth, valueWidth);

        if (body is not null)
        {
            AppendTextPostBody(output, body, headerWidth + valueWidth + 3);
        }

        return output.ToString();
    }

    private static List<KeyValuePair<string, string>> GetHeaders(HttpRequest request) =>
        request.Headers
            .Select(header => new KeyValuePair<string, string>(header.Key, header.Value.ToString()))
            .ToList();

    private static (int Header, int Value) GetColumnWidths(
        IReadOnlyCollection<KeyValuePair<string, string>> headers)
    {
        var headerWidth = Math.Max(
            "Request Headers".Length,
            headers.Count == 0 ? 0 : headers.Max(header => header.Key.Length));
        var valueWidth = Math.Max(
            "Request Values".Length,
            headers.Count == 0 ? 0 : headers.Max(header => header.Value.Length));

        return (headerWidth, valueWidth);
    }

    private static async Task<string?> GetPostBodyAsync(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method))
        {
            return null;
        }

        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(request.HttpContext.RequestAborted);
            var output = new StringBuilder();

            foreach (var field in form)
            {
                output.Append(field.Key).Append(" = ").AppendLine(field.Value.ToString());
            }

            foreach (var file in form.Files)
            {
                output.Append(file.Name)
                    .Append(" = ")
                    .Append(file.FileName)
                    .Append(" (")
                    .Append(file.Length)
                    .AppendLine(" bytes)");
            }

            return output.ToString().TrimEnd();
        }

        using var reader = new StreamReader(request.Body, Encoding.UTF8);
        return await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
    }

    private static void AppendHtmlInfoTable(StringBuilder output, HttpRequest request)
    {
        AppendHtmlRule(output, LabelWidth, DetailWidth, '=');
        AppendHtmlRow(output, "Date", DateTimeOffset.Now.ToString("r"), LabelWidth, DetailWidth, '=');
        AppendHtmlRow(output, "Hostname", Environment.MachineName, LabelWidth, DetailWidth, '=');
        AppendHtmlRow(output, "Request Method", request.Method, LabelWidth, DetailWidth, '=');
        AppendHtmlRow(output, "Request URI", GetRequestUri(request), LabelWidth, DetailWidth, '=');
        AppendHtmlRule(output, LabelWidth, DetailWidth, '=');
    }

    private static void AppendHtmlHeaderTable(
        StringBuilder output,
        IEnumerable<KeyValuePair<string, string>> headers,
        int headerWidth,
        int valueWidth)
    {
        AppendHtmlRule(output, headerWidth, valueWidth, '|');
        AppendHtmlRow(output, "Request Headers", "Request Values", headerWidth, valueWidth, '|', "white");
        AppendHtmlRule(output, headerWidth, valueWidth, '|');

        foreach (var header in headers)
        {
            AppendHtmlRow(output, header.Key, header.Value, headerWidth, valueWidth, ':');
        }

        AppendHtmlRule(output, headerWidth, valueWidth, '|');
    }

    private static void AppendHtmlPostBody(StringBuilder output, string body, int width)
    {
        var actualWidth = Math.Max(width, "POST Form".Length);
        output.Append("<span class=\"gray\">+ ")
            .Append(new string('-', actualWidth))
            .AppendLine(" +</span>");
        output.Append("<span class=\"gray\">|</span><span class=\"white\"> ")
            .Append("POST Form".PadRight(actualWidth))
            .AppendLine(" </span><span class=\"gray\">|</span>");
        output.Append("<span class=\"gray\">+ ")
            .Append(new string('-', actualWidth))
            .AppendLine(" +</span>");
        output.Append("<span class=\"yellow\"> ")
            .Append(WebUtility.HtmlEncode(body))
            .AppendLine("</span>");
        output.Append("<span class=\"gray\">+ ")
            .Append(new string('-', actualWidth))
            .AppendLine(" +</span>");
    }

    private static void AppendHtmlRule(StringBuilder output, int leftWidth, int rightWidth, char separator)
    {
        output.Append("<span class=\"gray\">+ ")
            .Append(new string('-', leftWidth))
            .Append(' ')
            .Append(separator)
            .Append(' ')
            .Append(new string('-', rightWidth))
            .AppendLine(" +</span>");
    }

    private static void AppendHtmlRow(
        StringBuilder output,
        string label,
        string value,
        int labelWidth,
        int valueWidth,
        char separator,
        string valueClass = "yellow")
    {
        output.Append("<span class=\"gray\">|</span><span class=\"green\"> ")
            .Append(WebUtility.HtmlEncode(label.PadRight(labelWidth)))
            .Append(" </span><span class=\"gray\">")
            .Append(separator)
            .Append("</span><span class=\"")
            .Append(valueClass)
            .Append("\"> ")
            .Append(WebUtility.HtmlEncode(value.PadRight(valueWidth)))
            .AppendLine(" </span><span class=\"gray\">|</span>");
    }

    private static void AppendTextInfoTable(StringBuilder output, HttpRequest request)
    {
        AppendTextRule(output, LabelWidth, DetailWidth, '=');
        AppendTextRow(output, "Date", DateTimeOffset.Now.ToString("r"), LabelWidth, DetailWidth, '=');
        AppendTextRow(output, "Hostname", Environment.MachineName, LabelWidth, DetailWidth, '=');
        AppendTextRow(output, "Request Method", request.Method, LabelWidth, DetailWidth, '=');
        AppendTextRow(output, "Request URI", GetRequestUri(request), LabelWidth, DetailWidth, '=');
        AppendTextRule(output, LabelWidth, DetailWidth, '=');
    }

    private static void AppendTextHeaderTable(
        StringBuilder output,
        IEnumerable<KeyValuePair<string, string>> headers,
        int headerWidth,
        int valueWidth)
    {
        AppendTextRule(output, headerWidth, valueWidth, '|');
        AppendTextRow(
            output,
            "Request Headers",
            "Request Values",
            headerWidth,
            valueWidth,
            '|',
            Reset);
        AppendTextRule(output, headerWidth, valueWidth, '|');

        foreach (var header in headers)
        {
            AppendTextRow(output, header.Key, header.Value, headerWidth, valueWidth, ':');
        }

        AppendTextRule(output, headerWidth, valueWidth, '|');
    }

    private static void AppendTextPostBody(StringBuilder output, string body, int width)
    {
        var actualWidth = Math.Max(width, "POST Form".Length);
        output.AppendLine($"{Gray}+ {new string('-', actualWidth)} +{Reset}");
        output.AppendLine($"{Gray}|{Reset} {"POST Form".PadRight(actualWidth)} {Gray}|{Reset}");
        output.AppendLine($"{Gray}+ {new string('-', actualWidth)} +{Reset}");
        output.AppendLine($"{Yellow} {body}{Reset}");
        output.AppendLine($"{Gray}+ {new string('-', actualWidth)} +{Reset}");
    }

    private static void AppendTextRule(StringBuilder output, int leftWidth, int rightWidth, char separator) =>
        output.AppendLine(
            $"{Gray}+ {new string('-', leftWidth)} {separator} {new string('-', rightWidth)} +{Reset}");

    private static void AppendTextRow(
        StringBuilder output,
        string label,
        string value,
        int labelWidth,
        int valueWidth,
        char separator,
        string valueColor = Yellow) =>
        output.AppendLine(
            $"{Gray}|{Green} {label.PadRight(labelWidth)} {Gray}{separator}{valueColor} " +
            $"{value.PadRight(valueWidth)} {Gray}|{Reset}");

    private static string GetRequestUri(HttpRequest request) =>
        $"{request.PathBase}{request.Path}{request.QueryString}";
}
