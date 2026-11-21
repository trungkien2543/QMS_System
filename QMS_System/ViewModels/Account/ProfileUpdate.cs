using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Account
{
    // Cập nhật từng phần: trường nào null thì giữ nguyên giá trị hiện tại
    public class ProfileUpdate
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [StringLength(255)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string? Email { get; set; }

        // null = giữ nguyên, chuỗi rỗng = xóa số điện thoại
        [StringLength(20)]
        [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? Phone { get; set; }

        // Ảnh gửi lên dạng multipart/form-data; AccountSvc đọc ra byte[] và kiểm tra. null = giữ ảnh cũ
        public IFormFile? Avatar { get; set; }
    }
}
