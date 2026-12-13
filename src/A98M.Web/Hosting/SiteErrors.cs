using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Diagnostics;

namespace A98M.Web.Hosting;

internal static class SiteErrors
{
    public static async Task HandleExceptionAsync(HttpContext context)
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("A98M.Web.Errors");
        logger.LogError("Unhandled request {TraceId} failed with {FailureType}", context.TraceIdentifier,
            feature?.Error.GetType().Name ?? "Unknown");
        await WriteAsync(context);
    }

    public static async Task WriteAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/health") ||
            context.Request.Path.StartsWithSegments("/Admin/Health"))
            return;

        var english = context.Request.Path.StartsWithSegments("/en", StringComparison.Ordinal);
        var status = context.Response.StatusCode;
        var title = (status, english) switch
        {
            (404, true) => "Page not found",
            (404, false) => "صفحه پیدا نشد",
            (410, true) => "Page removed",
            (410, false) => "صفحه حذف شده است",
            (500, true) => "Something went wrong",
            (500, false) => "خطایی رخ داد",
            _ => ""
        };
        if (title.Length == 0)
            return;

        var language = english ? "en" : "fa";
        var direction = english ? "ltr" : "rtl";
        var home = english ? "Home" : "خانه";
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync($"""
            <!doctype html>
            <html lang="{language}" dir="{direction}">
            <meta charset="utf-8">
            <title>{status} {HtmlEncoder.Default.Encode(title)}</title>
            <main><h1>{status} {HtmlEncoder.Default.Encode(title)}</h1><a href="/{language}">{HtmlEncoder.Default.Encode(home)}</a></main>
            </html>
            """);
    }
}

