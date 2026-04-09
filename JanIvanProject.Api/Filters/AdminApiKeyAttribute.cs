using JanIvanProject.Api.Models.Config;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace JanIvanProject.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class AdminApiKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    private const string ApiKeyHeader = "X-Api-Key";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var settings = context.HttpContext.RequestServices
            .GetRequiredService<IOptions<LotterySettings>>().Value;

        if (string.IsNullOrEmpty(settings.AdminApiKey))
        {
            context.Result = new ObjectResult(
                new { Message = "Admin API key is not configured on the server." })
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
            return;
        }

        if (!context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeader, out var providedKey)
            || providedKey != settings.AdminApiKey)
        {
            context.Result = new UnauthorizedObjectResult(
                new { Message = "Invalid or missing API key." });
            return;
        }

        await Task.CompletedTask;
    }
}
