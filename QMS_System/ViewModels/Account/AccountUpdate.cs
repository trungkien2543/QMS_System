using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Account
{
    // Cập nhật từng phần: trường nào null thì giữ nguyên giá trị hiện tại
    public class AccountUpdate
    {
        [StringLength(50, MinimumLength = 4)]
        [RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "Tên đăng nhập chỉ gồm chữ, số, dấu chấm, gạch ngang, gạch dưới")]
        public string? UserName { get; set; }

        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        // null = giữ nguyên, chuỗi rỗng = xóa số điện thoại
        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        public int? RoleId { get; set; }

        // null = giữ nguyên, chuỗi rỗng = bỏ phân quầy, có giá trị = đổi sang quầy đó
        [StringLength(50)]
        [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "Mã quầy chỉ gồm chữ, số, gạch ngang, gạch dưới")]
        public string? CounterCode { get; set; }

        [EnumDataType(typeof(AccountStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public AccountStatus? Status { get; set; }
    }
}
