namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    public class DidacticDto
    {
        public int DidacticId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? CourseNum { get; set; }
        public string? DidacticType { get; set; }
        public int? NumWeeks { get; set; }
        public int StartWeekId { get; set; }
        public int EndWeekId { get; set; }
        /// <summary>The emphasis type (SA or LA) a student needs</summary>
        public string? Requires { get; set; }
        /// <summary>Abbreviation of the primary emphasis a student needs</summary>
        public string? RequiresPrimaryEmphasis { get; set; }
        public int? ForcesClinicalEmphasisId { get; set; }
        /// <summary>Students who chose it; it cannot be deleted while there are any</summary>
        public int StudentCount { get; set; }
    }

    /// <summary>A VET course offered in one of the terms of a grad year's weeks</summary>
    public class DidacticCourseDto
    {
        public int TermCode { get; set; }
        public string CourseNum { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
    }

    public class PrimaryEmphasisDto
    {
        public string Abbreviation { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string EmphasisType { get; set; } = string.Empty;
    }
}
