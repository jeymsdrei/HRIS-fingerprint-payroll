namespace Hris.Helpers;

public static class PermissionHelper
{
    public static bool HasPermission(IEnumerable<string> userPermissions, string requiredPermission)
        => userPermissions.Contains(requiredPermission, StringComparer.OrdinalIgnoreCase);

    public static bool HasAnyPermission(IEnumerable<string> userPermissions, params string[] requiredPermissions)
        => requiredPermissions.Any(p => userPermissions.Contains(p, StringComparer.OrdinalIgnoreCase));

    public static bool HasModuleAccess(IEnumerable<string> userPermissions, string module)
        => userPermissions.Any(p => p.StartsWith($"VIEW_{module.ToUpper()}", StringComparison.OrdinalIgnoreCase)
                                 || p.StartsWith($"CREATE_{module.ToUpper()}", StringComparison.OrdinalIgnoreCase)
                                 || p.StartsWith($"EDIT_{module.ToUpper()}", StringComparison.OrdinalIgnoreCase)
                                 || p.StartsWith($"DELETE_{module.ToUpper()}", StringComparison.OrdinalIgnoreCase));
}