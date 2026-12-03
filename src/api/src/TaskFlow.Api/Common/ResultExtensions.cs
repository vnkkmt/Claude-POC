using TaskFlow.Application.Common.Results;

namespace TaskFlow.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult>? onSuccess = null) =>
        result.IsSuccess
            ? (onSuccess ?? (v => Results.Ok(v)))(result.Value)
            : result.Error!.ToProblem();

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();

    private static IResult ToProblem(this Error error) => error.Type switch
    {
        ErrorType.Validation => Results.ValidationProblem(
            error.ValidationErrors!.ToDictionary(), title: error.Description),
        ErrorType.NotFound => Results.Problem(error.Description, statusCode: StatusCodes.Status404NotFound, title: error.Code),
        ErrorType.Conflict => Results.Problem(error.Description, statusCode: StatusCodes.Status409Conflict, title: error.Code),
        _ => Results.Problem(error.Description, statusCode: StatusCodes.Status500InternalServerError, title: error.Code),
    };
}
