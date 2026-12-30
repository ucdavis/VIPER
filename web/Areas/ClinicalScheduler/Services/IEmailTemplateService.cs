using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports ColdFusion's manage templates page: email templates for external evaluations and welcome letters.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IEmailTemplateService
    {
        Task<List<EmailTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default);
        Task<EmailTemplateDto?> SaveTemplateAsync(int? templateId, SaveEmailTemplateRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        /// <summary>Returns false when the template does not exist</summary>
        Task<bool> DeleteTemplateAsync(int templateId, CancellationToken cancellationToken = default);
    }
}
