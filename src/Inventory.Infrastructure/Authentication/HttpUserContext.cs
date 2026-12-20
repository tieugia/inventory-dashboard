using Inventory.Application.Abstractions.Authentication;
using Microsoft.AspNetCore.Http;

namespace Inventory.Infrastructure.Authentication;

internal sealed class HttpUserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    public string Actor =>
        httpContextAccessor.HttpContext?.User.Actor()
        ?? throw new InvalidOperationException("User context is unavailable outside an authenticated HTTP request.");
}
