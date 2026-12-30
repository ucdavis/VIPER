using System.ComponentModel.DataAnnotations;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class SaveDidacticRequest
    {
        [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(4)] public string CourseNum { get; set; } = string.Empty;
        /// <summary>B for a block, SE for a secondary emphasis</summary>
        [Required, RegularExpression("^(B|SE)$", ErrorMessage = "Choose a type.")] public string DidacticType { get; set; } = string.Empty;
        [Required, Range(0, 99)] public int? NumWeeks { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Choose a start week.")] public int StartWeekId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Choose an end week.")] public int EndWeekId { get; set; }
        [StringLength(2)] public string? Requires { get; set; }
        [StringLength(3)] public string? RequiresPrimaryEmphasis { get; set; }
        public int? ForcesClinicalEmphasisId { get; set; }
    }
}
