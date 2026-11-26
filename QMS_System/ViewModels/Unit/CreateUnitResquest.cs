using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Unit
{
    public class CreateUnitRequest
    {
        [Required(ErrorMessage = "Mã đơn vị không được để trống")]
        [StringLength(50, ErrorMessage = "Mã đơn vị tối đa 50 ký tự")]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string Code { get; set; } = default!;

        [Required(ErrorMessage = "Tên đơn vị không được để trống")]
        [StringLength(255, ErrorMessage = "Tên đơn vị tối đa 255 ký tự")]
        public string Name { get; set; } = default!;

        [Required(ErrorMessage = "Tên hiển thị không được để trống")]
        [StringLength(100, ErrorMessage = "Tên hiển thị tối đa 100 ký tự")]
        public string DisplayName { get; set; } = default!;

        [Required(ErrorMessage = "Slogan không được để trống")]
        [StringLength(255, ErrorMessage = "Slogan tối đa 255 ký tự")]
        public string Slogan { get; set; } = default!;

        [Required(ErrorMessage = "Số điện thoại không được để trống")]
        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; } = default!;

        [Required(ErrorMessage = "Email không được để trống")]
        [StringLength(255, ErrorMessage = "Email tối đa 255 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = default!;

        [Required(ErrorMessage = "Website không được để trống")]
        [StringLength(255, ErrorMessage = "Website tối đa 255 ký tự")]
        [Url(ErrorMessage = "Website không hợp lệ")]
        public string Website { get; set; } = default!;

        // Nullable + Required để phân biệt "không gửi" với giá trị mặc định của enum
        [Required(ErrorMessage = "Trạng thái không được để trống")]
        [EnumDataType(typeof(UnitStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public UnitStatus? Status { get; set; }
    }
}
