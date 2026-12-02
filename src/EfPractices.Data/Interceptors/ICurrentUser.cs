namespace EfPractices.Data.Interceptors;

/// <summary>Who is making the change. The web app reads it from HttpContext; console/tests use "system".</summary>
public interface ICurrentUser
{
    string? UserName { get; }
}

public sealed class SystemUser : ICurrentUser
{
    public string? UserName => "system";
}
