namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// An externship request audit row with display names, as shown on the external request audit tab
    /// </summary>
    public class ExternalRequestAuditEntryDto
    {
        public int Id { get; set; }
        public int GradYear { get; set; }
        public string Area { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public int? ExternalRequestId { get; set; }
        public int? ExternshipId { get; set; }
        public string? StudentMothraId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
        public string ModifiedByName { get; set; } = string.Empty;
        public DateTime TimeStamp { get; set; }
    }
}
