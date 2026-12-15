using System.ComponentModel.DataAnnotations;
using Viper.Areas.ClinicalScheduler.Services;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class AddServiceChiefRequest
    {
        [Required, StringLength(100), RegularExpression(CampusEmail.Pattern, ErrorMessage = CampusEmail.PatternMessage)]
        public string Email { get; set; } = string.Empty;
    }
}
