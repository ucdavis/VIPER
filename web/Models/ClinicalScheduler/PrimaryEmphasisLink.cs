namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// Links a primary emphasis to a clinical emphasis (table link_PrimEmphasis_ClinEmphasis).
    /// Mapped only to list the clinical emphases students can choose.
    /// </summary>
    public class PrimaryEmphasisLink
    {
        public int Id { get; set; }
        public int ClinicalEmphasisId { get; set; }
    }
}
