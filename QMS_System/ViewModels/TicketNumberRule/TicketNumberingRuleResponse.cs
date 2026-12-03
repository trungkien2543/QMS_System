using QMS_System.Models;

namespace QMS_System.ViewModels.TicketNumberRule
{
    public class TicketNumberingRuleResponse
    {
        public int Id { get; set; }
        public NumberingScope Scope { get; set; }
        public string? UnitCode { get; set; }
        public string? ServiceCode { get; set; }
        public string? ServiceName { get; set; }
        public NumberingCodeSource CodeSource { get; set; }
        public string? ManualCode { get; set; }
        public NumberingCodePosition CodePosition { get; set; }
        public int StartNumber { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? UpdatedAt { get; set; }
    }
}
