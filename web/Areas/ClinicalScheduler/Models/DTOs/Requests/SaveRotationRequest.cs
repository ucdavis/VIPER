using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class SaveRotationRequest
    {
        [Required, StringLength(50)] public string Name { get; set; } = string.Empty;
        [Required, StringLength(10)] public string Abbreviation { get; set; } = string.Empty;
        [StringLength(3)] public string? SubjectCode { get; set; }
        // ColdFusion reads CrseNumb as an integer, so anything else breaks its course lookups
        [StringLength(4), RegularExpression(@"\s*[0-9]*\s*", ErrorMessage = "Course number must be digits.")]
        public string? CourseNumber { get; set; }
        [Range(1, int.MaxValue)] public int ServiceId { get; set; }
        [JsonRequired] public bool Assignable { get; set; }
        [JsonRequired] public bool Active { get; set; }
    }
}
