namespace QMS_System.ViewModels.Role
{
    public class RoleDetail
    {
        public int Id { get; set; }
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public List<string> ListPermission { get; set; } = new();
        public List<RoleAccount> Accounts { get; set; } = new();
    }
}
