using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.Customer
{
    public class CustomerFilterRequest
    {
        [StringLength(100, ErrorMessage = "Từ khóa tối đa 100 ký tự")]
        public string? Keyword { get; set; }

        [StringLength(50, ErrorMessage = "Mã đơn vị tối đa 50 ký tự")]
        public string? UnitCode { get; set; }

        [EnumDataType(typeof(CustomerStatus), ErrorMessage = "Trạng thái không hợp lệ")]
        public CustomerStatus? Status { get; set; }
    }
}
