using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Modules.Common.API.Extensions;
using Modules.Common.Domain.Results;
using IResult = Microsoft.AspNetCore.Http.IResult;

namespace Modules.Common.Tests.Unit;

/// <summary>
/// Covers <see cref="EndpointResultsExtensions"/>.
/// </summary>
/// <remarks>
/// The one place error types become status codes, so every endpoint depends on it. Covers
/// types no handler returns yet.
/// </remarks>
public class EndpointResultsExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.Failure, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unexpected, StatusCodes.Status500InternalServerError)]
    [InlineData(ErrorType.Custom, StatusCodes.Status400BadRequest)]
    public void ToProblem_MapsEachErrorTypeToItsStatusCode(ErrorType type, int expectedStatusCode)
    {
        var result = new[] { AnErrorOfType(type) }.ToProblem();

        Assert.Equal(expectedStatusCode, StatusCodeOf(result));
    }

    [Fact]
    public void ToProblem_TakesTheStatusFromTheFirst_WithSeveralErrors()
    {
        var result = new[]
        {
            Error.NotFound("Users.NotFound", "User was not found."),
            Error.Conflict("Users.CannotDeleteSelf", "You cannot delete your own account.")
        }.ToProblem();

        // One status code: handlers put the primary failure first.
        Assert.Equal(StatusCodes.Status404NotFound, StatusCodeOf(result));
    }

    [Fact]
    public void ToProblem_ReportsEveryErrorNotJustTheOneThatSetTheStatus()
    {
        var result = new[]
        {
            Error.Validation("Users.InvalidEmail", "Email is required."),
            Error.Validation("Users.InvalidPassword", "Password is too short.")
        }.ToProblem();

        var errors = ProblemDetailsOf(result).Errors;

        Assert.Equal(2, errors.Count);
        Assert.Equal(["Email is required."], errors["Users.InvalidEmail"]);
        Assert.Equal(["Password is too short."], errors["Users.InvalidPassword"]);
    }

    [Fact]
    public void ToProblem_KeysTheBodyByErrorCodeNotByDescription()
    {
        var result = new[] { Error.NotFound("Users.NotFound", "User 'abc' was not found.") }.ToProblem();

        // Clients branch on the code; rewording a description mustn't break them.
        Assert.True(ProblemDetailsOf(result).Errors.ContainsKey("Users.NotFound"));
    }

    [Fact]
    public void ToProblem_GroupsErrorsIntoOneEntry_WhenTheyShareACode()
    {
        var result = new[]
        {
            Error.Validation("Users.InvalidField", "Email is required."),
            Error.Validation("Users.InvalidField", "Password is required.")
        }.ToProblem();

        var errors = ProblemDetailsOf(result).Errors;

        // Otherwise the second error with the same code would be dropped.
        var descriptions = Assert.Single(errors).Value;
        Assert.Equal(["Email is required.", "Password is required."], descriptions);
    }

    [Fact]
    public void ToProblem_IsA500RatherThanAnEmptySuccess_WithNoErrors()
    {
        var result = Array.Empty<Error>().ToProblem();

        // Can only be a server bug, so it mustn't look like a 400.
        Assert.Equal(StatusCodes.Status500InternalServerError, StatusCodeOf(result));
    }

    [Fact]
    public void ToProblem_Throws_WithNullErrors()
    {
        Assert.Throws<ArgumentNullException>(() => ((IReadOnlyList<Error>)null!).ToProblem());
    }

    [Fact]
    public void ToProblemResult_MatchesTheListOverload_ForASingleError()
    {
        var error = Error.Unauthorized("Request.NotAuthenticated", "The request is not authenticated.");

        var single = error.ToProblemResult();
        var asList = new[] { error }.ToProblem();

        Assert.Equal(StatusCodeOf(asList), StatusCodeOf(single));
        Assert.Equal(
            ProblemDetailsOf(asList).Errors["Request.NotAuthenticated"],
            ProblemDetailsOf(single).Errors["Request.NotAuthenticated"]);
    }

    private static Error AnErrorOfType(ErrorType type) => type switch
    {
        ErrorType.Failure => Error.Failure("Test.Failure", "d"),
        ErrorType.Unexpected => Error.Unexpected("Test.Unexpected", "d"),
        ErrorType.Validation => Error.Validation("Test.Validation", "d"),
        ErrorType.Conflict => Error.Conflict("Test.Conflict", "d"),
        ErrorType.NotFound => Error.NotFound("Test.NotFound", "d"),
        ErrorType.Unauthorized => Error.Unauthorized("Test.Unauthorized", "d"),
        ErrorType.Forbidden => Error.Forbidden("Test.Forbidden", "d"),
        ErrorType.Custom => Error.Custom(42, "Test.Custom", "d"),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    // Via the framework's interfaces, so a different concrete IResult doesn't break these.
    private static int? StatusCodeOf(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;

    private static HttpValidationProblemDetails ProblemDetailsOf(IResult result) =>
        Assert.IsType<HttpValidationProblemDetails>(
            Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
}
