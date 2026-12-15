namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A grad year's settings (table Status): selection and externship request windows, default flags, publish flag
    /// </summary>
    public class YearSettingsDto
    {
        public int GradYear { get; set; }
        public DateTime OpenDate { get; set; }
        public DateTime CloseDate { get; set; }
        public int NumWeeks { get; set; }
        public string? SAStreamCrn { get; set; }
        public string? LAStreamCrn { get; set; }
        public DateTime? ExtRequestOpen { get; set; }
        public DateTime? ExtRequestDeadline { get; set; }
        public DateTime? ExtRequestReopen { get; set; }
        public bool DefaultGradYear { get; set; }
        public bool DefaultSelectionYear { get; set; }
        public bool PublishSchedule { get; set; }
    }
}
