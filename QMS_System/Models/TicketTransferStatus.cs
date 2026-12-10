using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public enum TicketTransferStatus
    {
        Pending = 0,        // chờ quầy nhận phản hồi
        Accepted = 1,       // quầy nhận đã tiếp nhận
        Rejected = 2,       // quầy nhận từ chối, trả về quầy yêu cầu
        AutoAccepted = 3    // quá hạn không phản hồi, tự nhận
    }

    public class TicketTransfer
    {
        public long Id { get; set; }

        public TicketTransferStatus Status { get; set; } = TicketTransferStatus.Pending;

        public DateTimeOffset RequestedAt { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? RespondedAt { get; set; }

        [StringLength(500)]
        public string? RejectReason { get; set; }

        public long TicketId { get; set; }
        public Ticket Ticket { get; set; } = default!;

        // Handling của quầy yêu cầu, đã đóng khi gửi yêu cầu
        public long FromHandlingId { get; set; }
        public TicketHandling FromHandling { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string FromCounterCode { get; set; } = default!;
        public Counter FromCounter { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string ToCounterCode { get; set; } = default!;
        public Counter ToCounter { get; set; } = default!;

        public int RequestedByAccountId { get; set; }
        public Account RequestedByAccount { get; set; } = default!;

        // null nếu hệ thống tự xử lý
        public int? RespondedByAccountId { get; set; }
        public Account? RespondedByAccount { get; set; }
    }
}
