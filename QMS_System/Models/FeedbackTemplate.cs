using System.ComponentModel.DataAnnotations;

namespace QMS_System.Models
{
    public class FeedbackTemplate
    {
        [Required]
        [StringLength(256)]
        public string Code { get; set; } = default!;

        [Required]
        [StringLength(50)]
        public string UnitCode { get; set; } = default!;
        public Unit Unit { get; set; } = default!;

        [Required(ErrorMessage = "Tên mẫu đánh giá không được để trống")]
        [StringLength(256)]
        public string Name { get; set; } = default!;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? UpdatedAt { get; set; }

        public ICollection<FeedbackQuestion> Questions { get; set; } = new List<FeedbackQuestion>();
    }
}
