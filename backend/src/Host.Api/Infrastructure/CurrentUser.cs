using System.Security.Claims;
using Fashire.Shared.Auth;

namespace Fashire.Host.Api.Infrastructure;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;
    public Guid Id => Guid.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;
    public string Role => Principal?.FindFirstValue(ClaimTypes.Role) ?? "";
    public bool IsAdmin => Role == Roles.Admin;
}
