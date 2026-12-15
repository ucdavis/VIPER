namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    /// <summary>
    /// A week of a grad year as shown on the manage weeks page. Week rows can be shared by two grad years.
    /// </summary>
    public class ManagedWeekDto
    {
        public int WeekId { get; set; }
        public int WeekNum { get; set; }
        public DateTime DateStart { get; set; }
        public DateTime DateEnd { get; set; }
        public int TermCode { get; set; }
        public bool ExtendedRotation { get; set; }
        public bool StartWeek { get; set; }
        public bool ForcedVacation { get; set; }
        /// <summary>Other grad years that share this week, so an edit changes them too</summary>
        public List<int> SharedWithGradYears { get; set; } = [];
    }
}
