using Microsoft.AspNetCore.Localization;

namespace A98M.Web.Hosting;

internal sealed class SiteCultureRoute : IRouteConstraint
{
    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values,
        RouteDirection routeDirection) =>
        values.TryGetValue(routeKey, out var value) && value is "fa" or "en";
}

internal sealed class SiteCultureProvider : RequestCultureProvider
{
    public override Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var culture = httpContext.GetRouteValue("culture") switch
        {
            "fa" => "fa-IR",
            "en" => "en-US",
            _ => null
        };
        return Task.FromResult(culture is null ? null : new ProviderCultureResult(culture));
    }
}

