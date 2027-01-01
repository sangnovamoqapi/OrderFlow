using OrderFlow.Api.Services;

namespace OrderFlow.Api.Middleware
{

    // Factory-activated middleware: resolved per request via AddScoped<TenantResolutionMiddleware>()
    public sealed class TenantResolutionMiddleware(TenantContext tenantContext) : IMiddleware
    {
        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            if (context.User.Identity?.IsAuthenticated == true)
            {
                var claimValue = context.User.FindFirst("tenant_id")?.Value;
                if (!Guid.TryParse(claimValue, out var tenantId))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        title = "Forbidden",
                        status = 403,
                        detail = "Authenticated JWT is missing a valid tenant_id claim."
                    }, context.RequestAborted);
                    return;
                }

                tenantContext.SetTenant(tenantId);
            }

            await next(context);
        }
    }
}