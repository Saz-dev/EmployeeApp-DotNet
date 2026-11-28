namespace EmployeeApp.Api.Security;

public static class AuthRoles
{
    public const string Admin = "Admin";
    public const string Viewer = "Viewer";
}

public static class AuthPolicies
{
    /// <summary>Create / update / delete employees and departments. Satisfied by the Admin role only.</summary>
    public const string CanManage = "CanManage";
}
