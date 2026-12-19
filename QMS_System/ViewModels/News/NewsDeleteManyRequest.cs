using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.News
{
    public class NewsDeleteManyRequest
    {
        [Required(ErrorMessage = "Chưa chọn tin tức cần xóa")]
        [MinLength(1, ErrorMessage = "Chưa chọn tin tức cần xóa")]
        public List<int> Ids { get; set; } = new();
    }
}
