namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// What a grad year rollover created
    /// </summary>
    public class RolloverResultDto
    {
        public int GradYear { get; set; }
        public int WeeksCreated { get; set; }
        public int WeeksReused { get; set; }
        public int DidacticsCopied { get; set; }
        public int WeeklyPrefsCreated { get; set; }
    }
}
