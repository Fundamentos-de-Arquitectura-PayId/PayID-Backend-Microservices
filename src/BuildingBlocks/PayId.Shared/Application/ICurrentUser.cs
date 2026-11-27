using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PayId.Shared.Domain;

namespace PayId.Shared.Application;

/// <summary>Usuario autenticado de la petición actual (claim "sub" del JWT).</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
    bool IsAuthenticated { get; }
}

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor = accessor;

    public bool IsAuthenticated => _accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid UserId
    {
        get
        {
            var user = _accessor.HttpContext?.User;
            var value = user?.FindFirst("sub")?.Value ?? user?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(value, out var id) ? id : throw new UnauthorizedException("Token sin identificador de usuario.");
        }
    }
}
