namespace mini_red_social1.Security;

public static class AuthorizationPolicies
{
    public const string PermissionClaim = "permission";
    public const string ApiRead = "api.read";
    public const string ApiWrite = "api.write";
    public const string ManageUsers = "users.manage";
    public const string ManageGroups = "groups.manage";
    public const string AdminScreens = "admin.screens";

    public static IReadOnlyCollection<string> GetPermissions(string groupName)
    {
        var normalizedName = groupName.Trim().ToLowerInvariant();
        if (normalizedName is "admin" or "administrator" or "administrador")
        {
            return [ApiRead, ApiWrite, ManageUsers, ManageGroups, AdminScreens];
        }

        if (normalizedName is "editor" or "moderator" or "moderador")
        {
            return [ApiRead, ApiWrite];
        }

        return [ApiRead];
    }
}
