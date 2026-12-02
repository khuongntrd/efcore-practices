namespace EfPractices.Web.Auth;

using EfPractices.Data.Interceptors;

/// <summary>Feeds the audit interceptors (Practice 39/40) with the signed-in user's name.</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? UserName => accessor.HttpContext?.User.Identity?.IsAuthenticated == true
        ? accessor.HttpContext.User.Identity.Name
        : "anonymous";
}
