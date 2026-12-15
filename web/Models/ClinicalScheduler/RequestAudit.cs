namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A change to a student's selection requests (vacation, services, didactics, emphasis, externships).
    /// StudentMothraId is the student; ModifiedBy is the user who made the change.
    /// </summary>
    public class RequestAudit
    {
        public int RequestAuditId { get; set; }
        public string Section { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string StudentMothraId { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
        public DateTime ModifiedTime { get; set; }
        public string Action { get; set; } = string.Empty;
    }
}
