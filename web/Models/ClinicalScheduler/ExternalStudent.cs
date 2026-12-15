namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A visiting student without a UC Davis account. Promoting sets MothraId once the student has one.
    /// </summary>
    public class ExternalStudent
    {
        public int ExternalStudentId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int GradYear { get; set; }
        public string? MothraId { get; set; }
        public int? StartWeekId { get; set; }
        public int? EndWeekId { get; set; }
    }
}
