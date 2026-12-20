namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A student's choice of service for a core service (table StudentCoreServices).
    /// Mapped only to tell whether a core service has been used.
    /// </summary>
    public class StudentCoreService
    {
        public int Id { get; set; }
        public int CoreId { get; set; }
    }
}
