namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    public class VisitorDto
    {
        public int Id { get; set; }
        public string MothraId { get; set; } = string.Empty;
        /// <summary>The Mothra ID when the person is not in AAUD</summary>
        public string FullName { get; set; } = string.Empty;
        public int StartWeekId { get; set; }
        public int EndWeekId { get; set; }
        /// <summary>Null when the week is not one of the grad year's weeks</summary>
        public int? StartWeekNum { get; set; }
        public int? EndWeekNum { get; set; }
    }

    public class ExternalStudentDto
    {
        public int ExternalStudentId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int GradYear { get; set; }
        /// <summary>Set once the student is promoted to a UC Davis account</summary>
        public string? MothraId { get; set; }
        /// <summary>The UC Davis mail ID of a promoted student</summary>
        public string? MailId { get; set; }
        public int? StartWeekId { get; set; }
        public int? EndWeekId { get; set; }
        /// <summary>Scheduled rotation weeks; a scheduled student cannot be deleted</summary>
        public int ScheduledWeeks { get; set; }
    }

    public class PersonOptionDto
    {
        public string MothraId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? MailId { get; set; }
    }
}
