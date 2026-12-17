using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrchardCore.Security;
using OrchardCore.Security.Permissions;
using System.Collections.Generic;
using System.Linq;
using System.Security.Principal;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

// Copied from AuthenticationContext.cs in OrchardCore.Tests.Apis.Context with minor modifications.
namespace Lombiq.SetupExtensions.Apis.Context;

internal sealed class PermissionContextAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly PermissionsContext _permissionsContext;

    public PermissionContextAuthorizationHandler(
        IHttpContextAccessor httpContextAccessor,
        IDictionary<string, PermissionsContext> permissionsContexts)
    {
        _permissionsContext = new PermissionsContext();

        if (httpContextAccessor.HttpContext?.Request.Headers.TryGetValue(nameof(PermissionsContext), out var headerValues) == true &&
            headerValues.ToString() is { Length: > 0 } headerString &&
            permissionsContexts.TryGetValue(headerString, out var permissionsContext))
        {
            _permissionsContext = permissionsContext;
        }
    }

    public PermissionContextAuthorizationHandler(PermissionsContext permissionsContext) => _permissionsContext = permissionsContext;

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (!_permissionsContext.UsePermissionsContext)
        {
            context.Succeed(requirement);
        }
        else if (_permissionsContext.AuthorizedPermissions.Contains(requirement.Permission))
        {
            context.Succeed(requirement);
        }
        else
        {
            context.Fail();
        }

        return Task.CompletedTask;
    }
}

internal sealed class AlwaysLoggedInApiAuthenticationHandler : AuthenticationHandler<ApiAuthorizationOptions>
{
    public AlwaysLoggedInApiAuthenticationHandler(
        IOptionsMonitor<ApiAuthorizationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(
            AuthenticateResult.Success(
                new AuthenticationTicket(
                    new System.Security.Claims.ClaimsPrincipal(new AlwaysLoggedInIdentity()), "Api")));
}

internal sealed class PermissionsContext
{
    public IEnumerable<Permission> AuthorizedPermissions { get; set; } = [];

    public bool UsePermissionsContext { get; set; }
}

internal sealed class AlwaysLoggedInIdentity : IIdentity
{
    public string AuthenticationType => "Always Authenticated";

    public bool IsAuthenticated => true;

    public string Name => "Lombiq Technologies";
}
