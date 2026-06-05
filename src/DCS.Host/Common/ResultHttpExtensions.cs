using DCS.Domain.Common;

namespace DCS.Host;

/// <summary>Translates a domain Result into an HTTP response, consistently across endpoints.</summary>
public static class ResultHttpExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        // Map the Error.Code (set by Error.NotFound / Error.Validation) to an HTTP status.
        return result.Error.Code switch
        {
            "NotFound" => Results.NotFound(new
            {
                result.Error.Code,
                result.Error.Message
            }),
            "Validation" => Results.BadRequest(new
            {
                result.Error.Code,
                result.Error.Message
            }),
            _ => Results.Problem(result.Error.Message),
        };
    }
}