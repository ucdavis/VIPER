using System.ComponentModel.DataAnnotations;

namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Requests
{
    public class SaveVisitorRequest
    {
        /// <summary>Required to add a visitor; ignored when changing a visitor's weeks</summary>
        [StringLength(8)] public string? MothraId { get; set; }
        [Range(1, int.MaxValue)] public int StartWeekId { get; set; }
        [Range(1, int.MaxValue)] public int EndWeekId { get; set; }
    }

    public class SaveExternalStudentRequest
    {
        [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
        [Required, EmailAddress, StringLength(500)] public string Email { get; set; } = string.Empty;
        public int? StartWeekId { get; set; }
        public int? EndWeekId { get; set; }
    }

    public class PromoteExternalStudentRequest
    {
        [Required, StringLength(100), RegularExpression(Services.CampusEmail.Pattern, ErrorMessage = Services.CampusEmail.PatternMessage)]
        public string CampusEmail { get; set; } = string.Empty;
    }
}
