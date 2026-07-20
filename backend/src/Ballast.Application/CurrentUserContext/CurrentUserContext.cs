using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Ballast.Domain.Entities.Identity;

namespace Ballast.Application.CurrentUserContext;

/// <summary>
/// Scoped implementation of <see cref="ICurrentUserContext"/>. Reads the id and roles from the validated
/// JWT on the current <see cref="HttpContext"/> (sub/roles claims; JwtBearer maps neither since MapInboundClaims=false).
/// </summary>
public sealed class CurrentUserContext(IHttpContextAccessor accessor) : ICurrentUserContext
{
    private const string AdminRoleName = RoleNames.Admin;

    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var principal = Principal;
            if (principal?.Identity?.IsAuthenticated != true)
                return null;
            var idClaim = principal.FindFirst("sub")?.Value
                          ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(idClaim, out var id) ? id : null;
        }
    }

    public string? Role
    {
        get
        {
            var roles = RoleClaims();
            if (roles.Count == 0) return null;
            return roles.FirstOrDefault(r => string.Equals(r, AdminRoleName, StringComparison.OrdinalIgnoreCase)) ?? roles[0];
        }
    }

    public bool IsAdmin => RoleClaims().Any(r => string.Equals(r, AdminRoleName, StringComparison.OrdinalIgnoreCase));

    private List<string> RoleClaims()
    {
        var principal = Principal;
        if (principal?.Identity?.IsAuthenticated != true)
            return [];
        return principal.FindAll("roles")
            .Concat(principal.FindAll("role"))
            .Concat(principal.FindAll(ClaimTypes.Role))
            .Select(c => c.Value)
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct()
            .ToList();
    }
}
