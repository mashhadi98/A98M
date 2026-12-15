using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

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

        var view = new ViewResult
        {
            ViewName = "/Views/Shared/SiteError.cshtml",
            StatusCode = status,
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            {
                Model = (language, status, title, detail)
            }
        };
        await view.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
    }
}

