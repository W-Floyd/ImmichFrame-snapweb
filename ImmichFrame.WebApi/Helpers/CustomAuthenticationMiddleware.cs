using ImmichFrame.Core.Interfaces;
using ImmichFrame.WebApi.Helpers;
using ImmichFrame.WebApi.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

public class CustomAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IGeneralSettings _settings;

    public CustomAuthenticationMiddleware(RequestDelegate next, IGeneralSettings settings)
    {
        _next = next;
        _settings = settings;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var scheme = GetScheme(context);

        if (scheme == ClientScheme && !string.IsNullOrEmpty(_settings.OidcAuthority))
        {
            var oidcResult = await context.AuthenticateAsync("OidcBearer");
            if (oidcResult.Succeeded)
            {
                context.User = oidcResult.Principal!;
                await _next(context);
                return;
            }
        }

        var result = await context.AuthenticateAsync(scheme);

        if (!result.Succeeded)
        {
            // File mode fails admin authentication on purpose. That is not a missing
            // password (401): the admin API is turned off (403), even with a bearer token.
            var fileManaged = scheme == ImmichFrameAdminAuthenticationHandler.SchemeName
                && context.RequestServices.GetService<AdminAuthService>()?.State == AdminUiState.File;
            context.Response.StatusCode = fileManaged
                ? StatusCodes.Status403Forbidden
                : StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync(result.Failure?.Message ?? "Unauthorized");
            return;
        }

        await _next(context);
    }

    private const string ClientScheme = "ImmichFrameScheme";

    private static string GetScheme(HttpContext context)
    {
        // Admin endpoints declare their scheme via [Authorize(AuthenticationSchemes = ...)];
        // everything else keeps the original client scheme behavior.
        var authorizeData = context.GetEndpoint()?.Metadata?.GetMetadata<IAuthorizeData>();
        if (authorizeData?.AuthenticationSchemes?.Contains(ImmichFrameAdminAuthenticationHandler.SchemeName) == true)
        {
            return ImmichFrameAdminAuthenticationHandler.SchemeName;
        }

        return ClientScheme;
    }
}
