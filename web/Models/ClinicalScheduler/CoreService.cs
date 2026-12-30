namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A core requirement of a clinical emphasis, met by any of its linked services
    /// </summary>
    public class CoreService
    {
        public int CoreId { get; set; }
        public string CoreName { get; set; } = string.Empty;
        public int? NumWeeks { get; set; }
        public int? CoreOrder { get; set; }
        public int? EmphasisId { get; set; }
        public int? MinWeeks { get; set; }
        public int? MaxWeeks { get; set; }
        public virtual ICollection<ServiceCoreService> ServiceLinks { get; set; } = new List<ServiceCoreService>();
    }
}
