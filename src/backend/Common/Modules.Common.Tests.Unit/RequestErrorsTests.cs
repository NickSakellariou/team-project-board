using Modules.Common.Domain.Errors;

namespace Modules.Common.Tests.Unit;

/// <summary>
/// Pins the code and message of every error in <see cref="RequestErrors"/>.
/// </summary>
/// <remarks>Codes are a client contract built from <c>nameof</c>, so a rename would change one silently.</remarks>
public class RequestErrorsTests
{
    [Fact]
    public void NotAuthenticated_HasTheExpectedCodeAndMessage()
    {
        var error = RequestErrors.NotAuthenticated();

        Assert.Equal("Request.NotAuthenticated", error.Code);
        Assert.Equal("The request is not authenticated.", error.Description);
    }
}
