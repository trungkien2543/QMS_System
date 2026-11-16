using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum NewsStatus
    {
        Draft = 0,
        Published = 1
    }

    public class News
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tiêu đề không được để trống")]
        [StringLength(255)]
        public string Title { get; set; } = default!;

        [Required(ErrorMessage = "Nội dung không được để trống")]
        public string Content { get; set; } = default!;

        public NewsStatus Status { get; set; } = NewsStatus.Draft;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? PublishedAt { get; set; }
        public List<byte[]> Attachments { get; set; } = new();   // ảnh/tệp nhẹ, lưu bytea[]

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;

        public Unit Unit { get; set; } = default!;

        public int PostedByAccountId { get; set; }
        public Account PostedByAccount { get; set; } = default!;

    }
}