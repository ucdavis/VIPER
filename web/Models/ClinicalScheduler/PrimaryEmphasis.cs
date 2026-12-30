namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A primary emphasis students can choose (table PrimaryEmphasis)
    /// </summary>
    public class PrimaryEmphasis
    {
        public int PrimaryEmphasisId { get; set; }
        public string? Name { get; set; }
        /// <summary>Such as SA or LA; what Didactic.Requires holds</summary>
        public string? EmphasisType { get; set; }
        /// <summary>What Didactic.RequiresPrimaryEmphasis holds</summary>
        public string? Abbreviation { get; set; }
    }
}
