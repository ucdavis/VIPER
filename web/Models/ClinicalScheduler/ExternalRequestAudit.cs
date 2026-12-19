namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A change to an externship request or externship
    /// </summary>
    public class ExternalRequestAudit
    {
        public int ExternalRequestAuditId { get; set; }
        public int? ExternalRequestId { get; set; }
        public int? ExternshipId { get; set; }
        public int GradYear { get; set; }
        public string? StudentMothraId { get; set; }
        public string Area { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
        public DateTime TimeStamp { get; set; }
        public string? Detail { get; set; }
    }
}
