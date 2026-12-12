namespace QMS_System.ViewModels.Feedback
{
    public class FeedbackAnswerRequest
    {
        public long QuestionId { get; set; }

        // MultipleChoice: id lựa chọn khách chọn
        public long? SelectedOptionId { get; set; }

        // TextInput: nội dung khách nhập
        public string? TextValue { get; set; }

        // StarRating: số sao khách chọn
        public int? StarValue { get; set; }
    }
}
