using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

// Rede de segurança para erros REALMENTE inesperados (bug, infra fora do ar, etc.) — os erros de
// negócio esperados (credencial inválida, e-mail duplicado, wishlist não encontrada...) não passam
// por aqui: eles viram Result.Failure na Application e são tratados pelo controller. Ver
// docs/architecture/02-solid.md ("Result vs exception").
public static class ExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseUnhandledExceptionSafetyNet(this WebApplication app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "An unexpected error occurred.",
                    detail = app.Environment.IsDevelopment() ? exception?.ToString() : null
                });
            });
        });

        return app;
    }
}
