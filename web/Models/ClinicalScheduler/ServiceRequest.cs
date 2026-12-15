namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A student's request for a service. Mapped only to tell whether a service is in use.
    /// </summary>
    public class ServiceRequest
    {
        public int RequestId { get; set; }
        public int ServiceId { get; set; }
    }
}
