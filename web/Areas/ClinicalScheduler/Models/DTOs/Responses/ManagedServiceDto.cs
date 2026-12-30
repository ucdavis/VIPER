namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A service as the management lists use it: every setting except the two long texts, and its chiefs
    /// </summary>
    public class ManagedServiceSummaryDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string ShortName { get; set; } = string.Empty;
        public int? MinWeeks { get; set; }
        public int? MaxWeeks { get; set; }
        public int? MinConsecutiveWeeks { get; set; }
        public int? MinStudents { get; set; }
        public int? MaxStudents { get; set; }
        public int? HardMin { get; set; }
        public int? HardMax { get; set; }
        public string? CereCode { get; set; }
        public string? VmacsService { get; set; }
        public int? CanvasCourseId { get; set; }
        public string? ScheduleEditPermission { get; set; }
        public bool Intensive { get; set; }
        public bool Approval { get; set; }
        public bool Externship { get; set; }
        public bool SummerUnderclass { get; set; }
        public bool SummerVisiting { get; set; }
        public bool EligForECWeekend { get; set; }
        public bool CountsForVMTHWeeks { get; set; }
        public bool Requestable { get; set; }
        public bool RateCrowding { get; set; }
        public bool Active { get; set; }
        public bool SAService { get; set; }
        public bool LAService { get; set; }
        public DateTime? LastModified { get; set; }
        public string? ModifiedBy { get; set; }
        public string? ModifiedByName { get; set; }
        public List<ServiceChiefDto> Chiefs { get; set; } = [];
    }

    /// <summary>
    /// A service with every setting the manage services page edits
    /// </summary>
    public class ManagedServiceDto : ManagedServiceSummaryDto
    {
        public string? Description { get; set; }
        public string? Equipment { get; set; }
    }

    public class ServiceChiefDto
    {
        public int Id { get; set; }
        public string MothraId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
    }
}
