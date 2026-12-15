using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    /// <summary>
    /// New dates, term and flags for a week
    /// </summary>
    public class UpdateWeekRequest : IValidatableObject
    {
        [Required] public DateTime? DateStart { get; set; }
        [Required] public DateTime? DateEnd { get; set; }
        [Range(100000, 999999)] public int TermCode { get; set; }
        [JsonRequired] public bool ExtendedRotation { get; set; }
        [JsonRequired] public bool StartWeek { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DateEnd < DateStart)
            {
                yield return new ValidationResult("The week must not end before it starts.", [nameof(DateEnd)]);
            }
        }
    }
}
