using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    /// <summary>
    /// A service's settings, as the ColdFusion service form edits them
    /// </summary>
    public class SaveServiceRequest : IValidatableObject
    {
        [Required, StringLength(50)] public string ServiceName { get; set; } = string.Empty;
        [Required, StringLength(50)] public string ShortName { get; set; } = string.Empty;
        [Range(0, 99)] public int? MinWeeks { get; set; }
        [Range(0, 99)] public int? MaxWeeks { get; set; }
        [Required, Range(0, 9)] public int? MinConsecutiveWeeks { get; set; }
        [Range(0, 99)] public int? MinStudents { get; set; }
        [Range(0, 99)] public int? MaxStudents { get; set; }
        [Range(0, 99)] public int? HardMin { get; set; }
        [Range(0, 99)] public int? HardMax { get; set; }
        [StringLength(25)] public string? CereCode { get; set; }
        [StringLength(50)] public string? VmacsService { get; set; }
        [Range(1, int.MaxValue)] public int? CanvasCourseId { get; set; }
        [StringLength(100)] public string? ScheduleEditPermission { get; set; }
        public string? Description { get; set; }
        public string? Equipment { get; set; }
        [JsonRequired] public bool Intensive { get; set; }
        [JsonRequired] public bool Approval { get; set; }
        [JsonRequired] public bool Externship { get; set; }
        [JsonRequired] public bool SummerUnderclass { get; set; }
        [JsonRequired] public bool SummerVisiting { get; set; }
        [JsonRequired] public bool EligForECWeekend { get; set; }
        [JsonRequired] public bool CountsForVMTHWeeks { get; set; }
        [JsonRequired] public bool Requestable { get; set; }
        [JsonRequired] public bool RateCrowding { get; set; }
        [JsonRequired] public bool Active { get; set; }
        [JsonRequired] public bool SAService { get; set; }
        [JsonRequired] public bool LAService { get; set; }

        /// <summary>
        /// When set, also write MinStudents and MaxStudents to the weekly preferences of the service's
        /// active rotations for every week of this grad year
        /// </summary>
        public int? ApplyStudentLimitsToGradYear { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (MinStudents > MaxStudents)
            {
                yield return new ValidationResult("Minimum students cannot exceed the maximum.", [nameof(MinStudents)]);
            }
            if (MinWeeks > MaxWeeks)
            {
                yield return new ValidationResult("Minimum weeks cannot exceed the maximum.", [nameof(MinWeeks)]);
            }
            if (HardMin > HardMax)
            {
                yield return new ValidationResult("The hard minimum cannot exceed the hard maximum.", [nameof(HardMin)]);
            }
            if (ApplyStudentLimitsToGradYear != null && (MinStudents == null || MaxStudents == null))
            {
                yield return new ValidationResult("Set minimum and maximum students to update weekly preferences.", [nameof(ApplyStudentLimitsToGradYear)]);
            }
        }
    }
}
