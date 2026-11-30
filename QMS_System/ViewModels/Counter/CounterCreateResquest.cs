using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Counter
{
    public class CounterCreateRequest
    {
        [Required(ErrorMessage = "Mã quầy không được để trống")]
        [StringLength(50)]
        [RegularExpression(
            @"^[A-Za-z0-9_-]+$",
            ErrorMessage = "Mã quầy chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tên quầy không được để trống")]
        [StringLength(100)]
        [RegularExpression(
            @"^[\p{L}\p{N}\s_-]+$",
            ErrorMessage = "Tên quầy chỉ được chứa chữ, số, khoảng trắng, dấu gạch ngang và gạch dưới")]
        public string Name { get; set; } = default!;

        [StringLength(500)]
        public string? Description { get; set; }

        public CounterStatus Status { get; set; } = CounterStatus.Active;

        public List<string> ServiceCodes { get; set; } = new();
    }
}
