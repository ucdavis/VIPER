using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class UpdateWeeklyPrefsRequest : IValidatableObject
    {
        [Required, MinLength(1)] public List<WeeklyPrefUpdate> Weeks { get; set; } = [];

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Weeks.Contains(null!)) yield return new ValidationResult("Every week is required.", [nameof(Weeks)]);
        }
    }

    public class WeeklyPrefUpdate : IValidatableObject
    {
        [Range(1, int.MaxValue)] public int RotationWeeklyPrefId { get; set; }
        [JsonRequired, Range(0, 99)] public int MinStudents { get; set; }
        [JsonRequired, Range(0, 99)] public int MaxStudents { get; set; }
        [JsonRequired] public bool Closed { get; set; }
        [JsonRequired] public bool Virtual { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MinStudents > MaxStudents)
            {
                yield return new ValidationResult("Minimum students cannot exceed the maximum.", [nameof(MinStudents)]);
            }
        }
    }

    public class SetGradeModeRequest
    {
        /// <summary>letter, pnp or any. Null on a week block returns it to the rotation's grade mode.</summary>
        // RegularExpression lets an empty string through
        [MinLength(1), RegularExpression("^(letter|pnp|any)$")] public string? GradeMode { get; set; }
    }
}
