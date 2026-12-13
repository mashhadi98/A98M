using A98M.Infrastructure.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace A98M.Web.Controllers;

public sealed record HealthResponse(string Status);

[ApiController]
public sealed class HealthController(HealthCheckService healthChecks) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("/health/live")]
    public ActionResult<HealthResponse> Live() => Ok(new HealthResponse("healthy"));

    [Authorize(Policy = AccountsServices.AdminPolicy)]
    [HttpGet("/Admin/Health/Ready")]
    public async Task<ActionResult<HealthResponse>> Ready(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));

        try
        {
            var report = await healthChecks.CheckHealthAsync(check => check.Tags.Contains("sql"), timeout.Token);
            if (report.Status == HealthStatus.Healthy)
                return Ok(new HealthResponse("healthy"));
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // A database timeout means the application is not ready.
        }

        return StatusCode(StatusCodes.Status503ServiceUnavailable, new HealthResponse("unhealthy"));
    }
}
