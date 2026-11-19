using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Role
{
    public class RoleUpsert
    {
        [Required(ErrorMessage = "Tên vai trò không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [StringLength(500)]
        public string? Description { get; set; }

        public List<string> ListPermission { get; set; } = new();
    }
}
