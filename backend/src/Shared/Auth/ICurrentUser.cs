namespace Fashire.Shared.Auth;

public static class Roles
{
    public const string Designer = "Designer";
    public const string Client = "Client";
    public const string Admin = "Admin";
}

public interface ICurrentUser
{
    Guid Id { get; }
    string Role { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin => Role == Roles.Admin;
}
