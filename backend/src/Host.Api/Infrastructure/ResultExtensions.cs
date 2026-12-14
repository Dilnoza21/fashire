using Fashire.Shared.Results;
using Microsoft.AspNetCore.Mvc;

namespace Fashire.Host.Api.Infrastructure;

public static class ResultExtensions
{
    public static ActionResult ToActionResult<T>(this Result<T> result, int successStatus = StatusCodes.Status200OK) =>
        result.IsSuccess ? new ObjectResult(result.Value) { StatusCode = successStatus } : Problem(result.Error!);

    public static ActionResult ToActionResult(this Result result) =>
        result.IsSuccess ? new NoContentResult() : Problem(result.Error!);

    public static ObjectResult Problem(Error error)
    {
        var status = error.Kind switch
        {
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.PaymentFailed => StatusCodes.Status402PaymentRequired,
            ErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status400BadRequest,
        };
        var problem = new ProblemDetails { Status = status, Title = error.Message, Type = error.Code };
        problem.Extensions["code"] = error.Code;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { "application/problem+json" } };
    }
}
