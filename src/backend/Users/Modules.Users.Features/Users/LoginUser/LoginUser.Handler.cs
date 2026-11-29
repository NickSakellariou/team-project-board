using Modules.Common.Domain.Handlers;
using Modules.Common.Domain.Results;
using Modules.Users.Domain.Authentication;

namespace Modules.Users.Features.Users.LoginUser;

/// <summary>Handles <see cref="LoginUserRequest"/>.</summary>
internal interface ILoginUserHandler : IHandler
{
    /// <summary>Verifies the credentials and issues tokens.</summary>
    Task<Result<LoginUserResponse>> HandleAsync(LoginUserRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Signs a user in.
/// </summary>
/// <remarks>
/// Thin on purpose: the work is in <see cref="IAuthenticationService"/>. Sign-in business
/// rules would go here.
/// </remarks>
internal sealed class LoginUserHandler(IAuthenticationService authenticationService) : ILoginUserHandler
{
    /// <inheritdoc />
    public async Task<Result<LoginUserResponse>> HandleAsync(
        LoginUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(request.Email, request.Password, cancellationToken);

        if (result.IsError)
        {
            return Result<LoginUserResponse>.FromErrors(result.Errors);
        }

        var tokens = result.Value!;

        return new LoginUserResponse(tokens.AccessToken, tokens.RefreshToken, tokens.ExpiresAtUtc);
    }
}
