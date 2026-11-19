namespace QMS_System.ViewModels.Role
{
    public class RoleAccount
    {
        public int Id { get; set; }
        public string Username { get; set; } = default!; // đổi theo Account
        public string? FullName { get; set; }            // đổi theo Account
    }
}
