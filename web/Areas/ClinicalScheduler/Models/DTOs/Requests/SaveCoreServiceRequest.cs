using System.ComponentModel.DataAnnotations;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class SaveCoreServiceRequest : IValidatableObject
    {
        [Required, StringLength(50)] public string CoreName { get; set; } = string.Empty;
        [Range(1, int.MaxValue)] public int EmphasisId { get; set; }
        [Required, Range(0, 52)] public int? NumWeeks { get; set; }
        [Range(0, 52)] public int? MinWeeks { get; set; }
        [Range(0, 52)] public int? MaxWeeks { get; set; }
        [Required, Range(0, 999)] public int? CoreOrder { get; set; }
        /// <summary>The services that satisfy this core; any others are unlinked</summary>
        public List<int> ServiceIds { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // Matches the CK_CoreService_MinMaxWeeks constraint
            if ((MinWeeks == null) != (MaxWeeks == null))
            {
                yield return new ValidationResult("Set both minimum and maximum weeks, or neither.", [nameof(MinWeeks)]);
            }
            else if (MinWeeks > MaxWeeks)
            {
                yield return new ValidationResult("Minimum weeks cannot exceed the maximum.", [nameof(MinWeeks)]);
            }
        }
    }
}
