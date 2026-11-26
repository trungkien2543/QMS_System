using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Unit
{
    public class UpdateUnitRequest
    {
        [StringLength(255, ErrorMessage = "Tên đơn vị tối đa 255 ký tự")]
        public string? Name { get; set; }

        [StringLength(100, ErrorMessage = "Tên hiển thị tối đa 100 ký tự")]
        public string? DisplayName { get; set; }

        [StringLength(255, ErrorMessage = "Slogan tối đa 255 ký tự")]
        public string? Slogan { get; set; }

        [StringLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự")]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        [StringLength(255, ErrorMessage = "Email tối đa 255 ký tự")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        [StringLength(255, ErrorMessage = "Website tối đa 255 ký tự")]
        [Url(ErrorMessage = "Website không hợp lệ")]
        public string? Website { get; set; }

        [EnumDataType(typeof(UnitStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public UnitStatus? Status { get; set; }
    }
}
