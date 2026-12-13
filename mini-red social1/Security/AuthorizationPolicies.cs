using mini_red_social1.Models;

namespace mini_red_social1.Security;

public static class AuthorizationPolicies
{
    public const string PermissionClaim = "permission";
    public const string ApiRead = "api.read";
    public const string ApiWrite = "api.write";
    public const string ManageUsers = "users.manage";
    public const string ManageGroups = "groups.manage";
    public const string AdminScreens = "admin.screens";

    public static IReadOnlyCollection<string> GetPermissions(Roles role)
    {
        var permissions = new List<string>();
        if (role.api_read || role.api_write) permissions.Add(ApiRead);
        if (role.api_write) permissions.Add(ApiWrite);
        if (role.users_manage) permissions.Add(ManageUsers);
        if (role.groups_manage) permissions.Add(ManageGroups);
        if (role.admin_screens) permissions.Add(AdminScreens);
        return permissions;
    }
}
