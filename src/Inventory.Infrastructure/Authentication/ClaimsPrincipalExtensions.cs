using System.Security.Claims;

namespace Inventory.Infrastructure.Authentication;

public static class ClaimsPrincipalExtensions
{
    public static string Actor(this ClaimsPrincipal user) =>
        user.Identity?.Name ?? throw new InvalidOperationException("Endpoint is missing RequireAuthorization().");
}
