namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A distinct area and action pair, for the external request audit "Action" filter
    /// </summary>
    public class AuditAreaActionDto
    {
        public string Area { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
    }
}
