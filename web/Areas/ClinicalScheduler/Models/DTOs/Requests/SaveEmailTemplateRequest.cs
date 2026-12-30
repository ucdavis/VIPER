using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class SaveEmailTemplateRequest
    {
        [Required, StringLength(50)] public string Label { get; set; } = string.Empty;
        [Required] public string Text { get; set; } = string.Empty;
        [Required, StringLength(250), RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Enter a From email address.")] public string FromEmail { get; set; } = string.Empty;
        [Required, StringLength(250)] public string FromName { get; set; } = string.Empty;
        [JsonRequired] public bool IsDefault { get; set; }
        [JsonRequired] public bool ExternshipLetter { get; set; }
        [JsonRequired] public bool Html { get; set; }
    }
}
