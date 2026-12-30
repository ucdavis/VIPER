namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A service that satisfies a core service (table link_Service_CoreService)
    /// </summary>
    public class ServiceCoreService
    {
        public int Id { get; set; }
        public int ServiceId { get; set; }
        public int CoreId { get; set; }
        public int? EmphasisId { get; set; }
        public virtual Service Service { get; set; } = null!;
        public virtual CoreService CoreService { get; set; } = null!;
    }
}
