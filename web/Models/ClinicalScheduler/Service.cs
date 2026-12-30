namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// Clinical Scheduler Service entity - maps directly to Clinical Scheduler database Service table
    /// This is distinct from CTS.Service which is used for cross-database view access
    /// </summary>
    public class Service
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string ShortName { get; set; } = string.Empty;
        public string? ScheduleEditPermission { get; set; }

        /// <summary>
        /// Evaluation frequency in weeks. Determines how often a primary evaluator is required.
        /// Examples: 1 = every week, 2 = every 2 weeks, null = use default logic (last week only)
        /// </summary>
		public int? MinConsecutiveWeeks { get; set; }

        public bool? Active { get; set; }
        public int? MinStudents { get; set; }
        public int? MaxStudents { get; set; }
        public int? HardMin { get; set; }
        public int? HardMax { get; set; }
        public int? MinWeeks { get; set; }
        public int? MaxWeeks { get; set; }
        public bool? Intensive { get; set; }
        public bool? Approval { get; set; }
        public int? Externship { get; set; }
        public string? Description { get; set; }
        public string? Equipment { get; set; }
        public bool? SummerUnderclass { get; set; }
        public bool? SummerVisiting { get; set; }
        public bool? EligForECWeekend { get; set; }
        public bool? Requestable { get; set; }
        public bool? RateCrowding { get; set; }
        public bool? CountsForVMTHWeeks { get; set; }
        public bool? SAService { get; set; }
        public bool? LAService { get; set; }
        public string? CereCode { get; set; }
        public string? VmacsService { get; set; }
        public int? CanvasCourseId { get; set; }
        public DateTime? LastModified { get; set; }
        public string? ModifiedBy { get; set; }

        // Navigation properties
        public virtual ICollection<Rotation> Rotations { get; set; } = new List<Rotation>();
    }
}
