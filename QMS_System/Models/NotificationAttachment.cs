using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class NotificationAttachment
    {
        public long Id { get; set; }

        public long NotificationId { get; set; }
        public Notification Notification { get; set; } = default!;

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
