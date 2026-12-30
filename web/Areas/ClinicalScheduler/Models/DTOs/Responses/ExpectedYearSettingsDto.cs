namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A grad year's CRNs from the course data and its number of weeks. Null when there is nothing to compare with.
    /// </summary>
    public class ExpectedYearSettingsDto
    {
        public string? SAStreamCrn { get; set; }
        public string? LAStreamCrn { get; set; }
        public int? NumWeeks { get; set; }
    }
}
