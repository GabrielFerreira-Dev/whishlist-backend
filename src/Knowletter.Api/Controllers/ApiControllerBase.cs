using System.Security.Claims;
using Knowletter.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Knowletter.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    protected ActionResult<T> FromResult<T>(Result<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Error(result);

    protected ActionResult FromResult(Result result) =>
        result.IsSuccess ? NoContent() : Error(result);

    private ObjectResult Error(Result result) => Problem(detail: result.Error, statusCode: result.ErrorType switch
    {
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    });
}
