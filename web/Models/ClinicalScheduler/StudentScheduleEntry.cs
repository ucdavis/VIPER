namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A student's rotation week (table studentSchedule). Mapped only for what promoting an external student needs:
    /// external students are scheduled under a placeholder Mothra ID plus their ExternalStudentId.
    /// </summary>
    public class StudentScheduleEntry
    {
        public int Id { get; set; }
        public string MothraId { get; set; } = string.Empty;
        public int? ExternalStudentId { get; set; }
    }
}
