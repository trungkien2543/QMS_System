using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels
{
    public class PagingRequest
    {
        [Range(1, int.MaxValue, ErrorMessage = "Trang phải lớn hơn hoặc bằng 1")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Kích thước trang từ 1 đến 100")]
        public int PageSize { get; set; } = 10;

        // Số dòng cần bỏ qua, dùng trong Skip(); property chỉ có get nên không bị bind từ query
        public int Skip => (Page - 1) * PageSize;
    }
}
