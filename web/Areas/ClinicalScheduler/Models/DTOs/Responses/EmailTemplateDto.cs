namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    public class EmailTemplateDto
    {
        public int TemplateId { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public bool ExternshipLetter { get; set; }
        public bool Html { get; set; }
        public DateTime Modified { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;
    }
}
