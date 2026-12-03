using Vrh;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Run(async context =>
{
    var appName = Environment.GetEnvironmentVariable("X_APP_NAME") ?? "vrh-dotnet";
    var siteName = Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME") ?? "local";
    var instanceId = Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")
        ?? Environment.MachineName;

    context.Response.Headers.CacheControl = context.Request.Path.Equals("/cache")
        ? "public, max-age=3600"
        : "no-store, no-cache, max-age=0";
    context.Response.Headers["X-App"] = $"{appName}; site={siteName}; instance={instanceId}";

    var additionalHeaders = ResponseHeaderParser.Parse(context.Request.Query["header"]);
    if (!additionalHeaders.IsValid)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync(additionalHeaders.Error!);
        return;
    }

    foreach (var header in additionalHeaders.Headers)
    {
        context.Response.Headers.Append(header.Name, header.Value);
    }

    var acceptsHtml = context.Request.GetTypedHeaders().Accept?
        .Any(value => value.MediaType.Value?.Equals(
            "text/html",
            StringComparison.OrdinalIgnoreCase) == true) == true;

    if (acceptsHtml)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(await RequestRenderer.RenderHtmlAsync(context.Request));
        return;
    }

    context.Response.ContentType = "text/plain; charset=utf-8";
    await context.Response.WriteAsync(await RequestRenderer.RenderTextAsync(context.Request));
});

app.Run();
