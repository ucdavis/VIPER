namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A management-tool audit row with display names, as shown on the admin audit tab
    /// </summary>
    public class AdminAuditEntryDto
    {
        public int Id { get; set; }
        public string Area { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public int? GradYear { get; set; }
        public int? RotationId { get; set; }
        public string? RotationName { get; set; }
        public DateTime? WeekStart { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;
        public string ModifiedByName { get; set; } = string.Empty;
        public DateTime TimeStamp { get; set; }
    }
}
