using Microsoft.AspNetCore.Mvc;
using TripWise.Domain;

namespace TripWise.Api;

public static class ErrorCodeProblemDetails
{
    public static void AddFallbackCode(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        problem.Extensions.TryAdd("code", FallbackCode(problem));
    }

    private static string FallbackCode(ProblemDetails problem) => problem switch
    {
        HttpValidationProblemDetails => ErrorCodes.ValidationFailed,
        { Status: >= StatusCodes.Status500InternalServerError } => ErrorCodes.UnexpectedError,
        _ => ErrorCodes.RequestFailed,
    };
}
