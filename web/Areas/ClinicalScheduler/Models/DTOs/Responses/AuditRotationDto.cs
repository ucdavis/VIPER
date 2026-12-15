namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>A rotation in the admin audit log, for its filter.</summary>
    public class AuditRotationDto
    {
        public int RotationId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
