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
        var detail = (status, english) switch
        {
            (404, true) => "Check the address or return to the homepage.",
            (404, false) => "نشانی را بررسی کنید یا به صفحهٔ اصلی برگردید.",
            (410, true) => "This page has been removed. You can continue from the homepage.",
            (410, false) => "این صفحه حذف شده است. می‌توانید از صفحهٔ اصلی ادامه دهید.",
            (_, true) => "The request could not be completed. Try again later.",
            _ => "درخواست انجام نشد. کمی بعد دوباره تلاش کنید."
        };
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = "text/html; charset=utf-8";
        if (HttpMethods.IsHead(context.Request.Method))
            return;

        var font = english ? "dm-sans" : "vazirmatn";
        await context.Response.WriteAsync($"""
            <!doctype html>
            <html lang="{language}" dir="{direction}">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <meta name="robots" content="noindex">
              <title>{status} {HtmlEncoder.Default.Encode(title)}</title>
              <link rel="stylesheet" href="/public-assets/{font}.css">
              <link rel="stylesheet" href="/public-assets/jetbrains-mono.css">
              <link rel="stylesheet" href="/css/error.css">
            </head>
            <body>
              <main class="error-terminal">
                <div class="error-titlebar" aria-hidden="true"><i></i><i></i><i></i></div>
                <div class="error-body">
                  <p class="error-command" dir="ltr" aria-hidden="true">$ status {status}</p>
                  <h1><bdi>{status}</bdi> {HtmlEncoder.Default.Encode(title)}</h1>
                  <p>{HtmlEncoder.Default.Encode(detail)}</p>
                  <a href="/{language}">{HtmlEncoder.Default.Encode(home)}</a>
                </div>
              </main>
            </body>
            </html>
            """, context.RequestAborted);
    }
}

