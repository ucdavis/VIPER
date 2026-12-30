namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// A didactic block or selective option offered in a grad year (table Didactic)
    /// </summary>
    public class Didactic
    {
        public int DidacticId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int StartWeekId { get; set; }
        public int EndWeekId { get; set; }
        public int GradYear { get; set; }
        public string? CourseNum { get; set; }
        public int? NumWeeks { get; set; }
        public string? DidacticType { get; set; }
        public string? Requires { get; set; }
        public string? RequiresPrimaryEmphasis { get; set; }
        public int? ForcesClinicalEmphasisId { get; set; }
        public bool? Active { get; set; }
    }
}
