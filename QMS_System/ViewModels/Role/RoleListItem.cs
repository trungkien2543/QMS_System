namespace QMS_System.ViewModels.Role
{
    public class RoleListItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public int PermissionCount { get; set; }
        public int AccountCount { get; set; }
    }
}
