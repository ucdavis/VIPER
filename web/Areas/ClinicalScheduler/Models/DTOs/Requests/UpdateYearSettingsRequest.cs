using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    /// <summary>
    /// New settings for an existing grad year. Setting a default flag clears it on every other year.
    /// </summary>
    public class UpdateYearSettingsRequest : IValidatableObject
    {
        [Required] public DateTime? OpenDate { get; set; }
        [Required] public DateTime? CloseDate { get; set; }
        [Range(1, 99)] public int NumWeeks { get; set; }
        [StringLength(5)] public string? SAStreamCrn { get; set; }
        [StringLength(5)] public string? LAStreamCrn { get; set; }
        [Required] public DateTime? ExtRequestOpen { get; set; }
        [Required] public DateTime? ExtRequestDeadline { get; set; }
        /// <summary>Null when externship requests do not reopen after the deadline</summary>
        public DateTime? ExtRequestReopen { get; set; }
        [JsonRequired] public bool DefaultGradYear { get; set; }
        [JsonRequired] public bool DefaultSelectionYear { get; set; }
        [JsonRequired] public bool PublishSchedule { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (CloseDate <= OpenDate)
            {
                yield return new ValidationResult("Selection must close after it opens.", [nameof(CloseDate)]);
            }
            if (ExtRequestDeadline <= ExtRequestOpen)
            {
                yield return new ValidationResult("The externship request deadline must be after it opens.", [nameof(ExtRequestDeadline)]);
            }
        }
    }
}
