namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A service chief: may edit schedules and select primary evaluators for the rotations of their service.
    /// </summary>
    public class ServiceChief
    {
        public int Id { get; set; }
        public string MothraId { get; set; } = string.Empty;
        public int ServiceId { get; set; }
    }
}
