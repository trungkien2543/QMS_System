namespace QMS_System.Authorization
{
    public static class PermissionCache
    {
        public static string Key(int roleId) => $"role-permissions:{roleId}";

        public static string AccountRoleKey(int accountId) => $"account-role:{accountId}";

    }
}
