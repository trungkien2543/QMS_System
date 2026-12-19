using QMS_System.Models;
using System.ComponentModel.DataAnnotations;

namespace QMS_System.ViewModels.News
{
    public class NewsCreateRequest
    {
        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(255, ErrorMessage = "Tiêu đề tối đa 255 ký tự")]
        public string Title { get; set; } = default!;

        [Required(ErrorMessage = "Nội dung không được để trống")]
        [StringLength(20000, ErrorMessage = "Nội dung tối đa 20000 ký tự")]
        public string Content { get; set; } = default!;

        public NewsStatus Status { get; set; } = NewsStatus.Draft;

        public DateTimeOffset? ExpiredAt { get; set; }

        public List<IFormFile>? Files { get; set; }
    }
}
