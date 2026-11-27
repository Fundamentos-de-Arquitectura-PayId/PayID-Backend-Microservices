using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PayId.Shared.Domain;

namespace PayId.Shared.Web;

/// <summary>Traduce las excepciones del dominio a respuestas ProblemDetails estandarizadas.</summary>
public sealed class PayIdExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflicto"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "No autorizado"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Acceso denegado"),
            LockedException => (StatusCodes.Status423Locked, "Cuenta bloqueada"),
            _ => (0, string.Empty)
        };
        if (status == 0) return false;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = exception.Message };
        if (exception is DomainException d) problem.Extensions["code"] = d.Code;
        if (exception is LockedException l) problem.Extensions["lockoutEndUtc"] = l.LockoutEndUtc;
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(problem, ct);
        return true;
    }
}
