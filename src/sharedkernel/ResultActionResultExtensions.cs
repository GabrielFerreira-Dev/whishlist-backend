using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

// Adaptador de apresentação: traduz um Result (Application) para o ActionResult/status HTTP certo.
// Fica no SharedKernel porque as duas Api (Auth e Core) precisam do mesmo mapeamento — é infraestrutura
// de apresentação compartilhada, não modelo de domínio.
public static class ResultActionResultExtensions
{
    // Para comandos sem valor de sucesso relevante para o chamador (ex.: logout): sucesso vira 204,
    // falha vira o status certo. Funciona tanto para Result quanto para Result<T> (Result<T> É-UM Result).
    public static ActionResult ToActionResult(this Result result, ControllerBase controller)
    {
        return result.IsSuccess ? controller.NoContent() : ToProblem(result, controller);
    }

    // Para quando o controller quer decidir sozinho como mapear o valor de sucesso (ex.: para um DTO
    // de resposta próprio da Api), mas ainda delegar a tradução do erro para o helper comum.
    public static ActionResult ToProblem(this Result result, ControllerBase controller)
    {
        var statusCode = result.ErrorType switch
        {
            ResultErrorType.Validation => StatusCodes.Status400BadRequest,
            ResultErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ResultErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ResultErrorType.NotFound => StatusCodes.Status404NotFound,
            ResultErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        return controller.Problem(detail: result.Error, statusCode: statusCode);
    }
}
