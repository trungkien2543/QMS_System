using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class Role
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên vai trò không được để trống")]
        [StringLength(100)]
        public string Name { get; set; } = default!;

        [StringLength(500)]
        public string? Description { get; set; }

        public List<string> ListPermission { get; set; } = new();

        public ICollection<Account> Accounts { get; set; } = new List<Account>();
    }
}
