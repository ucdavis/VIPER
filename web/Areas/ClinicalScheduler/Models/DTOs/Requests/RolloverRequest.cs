using System.ComponentModel.DataAnnotations;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    /// <summary>
    /// Create the next grad year: its settings, weeks from StartDate to EndDate, didactics and weekly prefs.
    /// </summary>
    public class RolloverRequest : IValidatableObject
    {
        [Range(2000, 2100)] public int NewGradYear { get; set; }
        [Required] public DateTime? StartDate { get; set; }
        [Required] public DateTime? EndDate { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Keeps the week arithmetic, which runs past the end date, inside DateTime's range
            if (StartDate?.Year is < 2000 or > 2100 || EndDate?.Year is < 2000 or > 2100)
            {
                yield return new ValidationResult("Choose dates between 2000 and 2100.", [nameof(StartDate), nameof(EndDate)]);
            }
            if (EndDate < StartDate)
            {
                yield return new ValidationResult("The end date must not be before the start date.", [nameof(EndDate)]);
            }
        }
    }
}
