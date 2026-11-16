using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class TicketFeedback
    {
        public long Id { get; set; }

        [Range(1, 5)]
        public byte StaffAttitudeRating { get; set; }

        [Range(1, 5)]
        public byte ProcessingTimeRating { get; set; }

        [Range(1, 5)]
        public byte FacilitiesRating { get; set; }

        [Range(1, 5)]
        public byte OverallSatisfactionRating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        // Khóa ngoại
        public long TicketHandlingId { get; set; }
        public TicketHandling TicketHandling { get; set; } = default!;
    }
}