namespace Viper.Models.ClinicalScheduler
{
    /// <summary>
    /// An email template for external evaluation requests and externship welcome letters
    /// </summary>
    public class ExternalEmailTemplate
    {
        public int TemplateId { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        /// <summary>Used for scheduled evaluation request emails</summary>
        public bool IsDefault { get; set; }
        /// <summary>Used for scheduled externship welcome letters</summary>
        public bool ExternshipLetter { get; set; }
        public bool Html { get; set; }
        public DateTime Modified { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;
    }
}
