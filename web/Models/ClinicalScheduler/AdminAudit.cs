namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A change made through the management tools (grade mode and similar settings)
    /// </summary>
    public class AdminAudit
    {
        public int AdminAuditId { get; set; }
        public string? MothraId { get; set; }
        public int? GradYear { get; set; }
        public int? RotationId { get; set; }
        public int? WeekId { get; set; }
        public int? ServiceId { get; set; }
        public string? Area { get; set; }
        public string? Message { get; set; }
        public string? Detail { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;
        public DateTime TimeStamp { get; set; }
    }
}
