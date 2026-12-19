namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    public class ClinicalEmphasisDto
    {
        public int ClinicalEmphasisId { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CoreServiceDto
    {
        public int CoreId { get; set; }
        public string CoreName { get; set; } = string.Empty;
        public int EmphasisId { get; set; }
        public int? NumWeeks { get; set; }
        public int? MinWeeks { get; set; }
        public int? MaxWeeks { get; set; }
        public int? CoreOrder { get; set; }
        /// <summary>Students have chosen services for this core, so it cannot be deleted</summary>
        public bool InUse { get; set; }
        public List<CoreServiceLinkDto> Services { get; set; } = [];
    }

    public class CoreServiceLinkDto
    {
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
    }
}
