using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Application;

namespace Pharmacy.Api;

internal static class HttpErrors
{
    public static ObjectResult ToHttp(this CategoryError error, ILogger logger) => error switch
    {
        CategoryError.AlreadyExists e => Problem(409, $"Category name '{e.Name}' is already in use."),
        CategoryError.NotFound e => Problem(404, $"Category '{e.Id.Value}' was not found."),
        CategoryError.Unhandled e => Unexpected(e.Cause, logger),
        _ => throw new ArgumentOutOfRangeException(nameof(error))
    };

    public static ObjectResult ToHttp(this MedicineError error, ILogger logger) => error switch
    {
        MedicineError.AlreadyExists e => Problem(409, $"Medicine title '{e.Title}' is already in use."),
        MedicineError.NotFound e => Problem(404, $"Medicine '{e.Id.Value}' was not found."),
        MedicineError.GroupsNotFound e => Problem(404, "One or more categories were not found.",
            e.Ids.Select(id => id.Value).ToArray()),
        MedicineError.Unhandled e => Unexpected(e.Cause, logger),
        _ => throw new ArgumentOutOfRangeException(nameof(error))
    };

    private static ObjectResult Unexpected(Exception cause, ILogger logger)
    {
        logger.LogError(cause, "Pharmacy operation failed");
        return Problem(500, "An unexpected error occurred.");
    }

    private static ObjectResult Problem(int status, string detail, Guid[]? missingCategoryIds = null)
    {
        var body = new ProblemDetails
        {
            Status = status,
            Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),
            Detail = detail
        };

        if (missingCategoryIds is not null)
        {
            body.Extensions["missingCategoryIds"] = missingCategoryIds;
        }

        return new ObjectResult(body)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }
}

internal sealed class CommandValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not ValidationException validation)
        {
            return false;
        }

        var errors = validation.Errors.GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());
        await Results.ValidationProblem(errors).ExecuteAsync(context);
        return true;
    }
}
