namespace EfPractices.Web.Endpoints;

using System.Security.Claims;
using EfPractices.Web.Auth;
using Microsoft.AspNetCore.Identity;

public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);

/// <summary>
/// Practice 49: token endpoints for API clients (mobile/SPA/CLI).
///   POST /api/auth/token    {email,password}   -> access + refresh token
///   POST /api/auth/refresh  {refreshToken}     -> NEW access + NEW refresh (old one revoked)
///   POST /api/auth/revoke   {refreshToken}     -> logout
///   GET  /api/auth/me       Authorization: Bearer <access token>
/// </summary>
public static class AuthApi
{
    public static IEndpointRouteBuilder MapAuthApi(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth").WithTags("Auth");

        g.MapPost("/token", async (LoginRequest req, UserManager<ApplicationUser> users,
            SignInManager<ApplicationUser> signIn, TokenService tokens, CancellationToken ct) =>
        {
            var user = await users.FindByEmailAsync(req.Email);
            if (user is null) return Results.Unauthorized();

            // Verifies the PBKDF2 hash AND applies lockout after repeated failures. Does not set a cookie.
            var result = await signIn.CheckPasswordSignInAsync(user, req.Password, lockoutOnFailure: true);
            if (result.IsLockedOut) return Results.Problem("Account locked. Try again later.", statusCode: 423);
            if (!result.Succeeded) return Results.Unauthorized();

            return Results.Ok(await tokens.IssueAsync(user, ct));
        });

        g.MapPost("/refresh", async (RefreshRequest req, TokenService tokens, CancellationToken ct) =>
            await tokens.RefreshAsync(req.RefreshToken, ct) is { } pair ? Results.Ok(pair) : Results.Unauthorized());

        g.MapPost("/revoke", async (RefreshRequest req, TokenService tokens, CancellationToken ct) =>
            await tokens.RevokeAsync(req.RefreshToken, ct) ? Results.NoContent() : Results.NotFound());

        g.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            name = user.Identity?.Name,
            claims = user.Claims.Select(c => new { c.Type, c.Value }),
        })).RequireAuthorization("Api");

        return app;
    }
}
