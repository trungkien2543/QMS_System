using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class NewsAttachment
    {
        public long Id { get; set; }

        public int NewsId { get; set; }
        public News News { get; set; } = default!;

        [Required]
        [StringLength(255)]
        public string FileName { get; set; } = default!;

        [Required]
        [StringLength(100)]
        public string ContentType { get; set; } = default!;

        public int Size { get; set; }

        public byte[] Data { get; set; } = default!;

        public DateTimeOffset CreatedAt { get; set; }
    }
}
