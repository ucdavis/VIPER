namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A visiting student with a UC Davis account, scheduled for a grad year between two weeks (table visitor)
    /// </summary>
    public class Visitor
    {
        public int Id { get; set; }
        public string MothraId { get; set; } = string.Empty;
        public int GradYear { get; set; }
        public int StartWeekId { get; set; }
        public int EndWeekId { get; set; }
        public string AddUser { get; set; } = string.Empty;
        public DateTime AddDate { get; set; }
        public string? ModifyUser { get; set; }
        public DateTime? ModifyDate { get; set; }
    }
}
