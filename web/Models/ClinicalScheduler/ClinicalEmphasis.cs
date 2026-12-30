namespace Viper.Models.ClinicalScheduler
{
    public class ClinicalEmphasis
    {
        public int ClinicalEmphasisId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool? Active { get; set; }
    }
}
