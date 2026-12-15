namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A student request audit row with display names, as shown on the request audit tab
    /// </summary>
    public class RequestAuditEntryDto
    {
        public int Id { get; set; }
        public string Section { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string StudentMothraId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string ModifiedBy { get; set; } = string.Empty;
        public string ModifiedByName { get; set; } = string.Empty;
        public DateTime TimeStamp { get; set; }
    }
}
