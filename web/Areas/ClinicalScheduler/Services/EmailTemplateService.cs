using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;
using Viper.Services;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public class EmailTemplateService : IEmailTemplateService
    {
        private const string InUseMessage = "Scheduled emails use this template. Make another template the default or externship letter first.";

        private readonly ClinicalSchedulerContext _context;
        private readonly IHtmlSanitizerService _sanitizer;

        public EmailTemplateService(ClinicalSchedulerContext context, IHtmlSanitizerService sanitizer)
        {
            _context = context;
            _sanitizer = sanitizer;
        }

        public async Task<List<EmailTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default)
        {
            var templates = await _context.ExternalEmailTemplates.AsNoTracking()
                .OrderBy(t => t.Label)
                .ToListAsync(cancellationToken);
            return templates.Select(ToSafeDto).ToList();
        }

        public async Task<EmailTemplateDto?> SaveTemplateAsync(int? templateId, SaveEmailTemplateRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var template = templateId == null
                ? _context.ExternalEmailTemplates.Add(new ExternalEmailTemplate()).Entity
                : await _context.ExternalEmailTemplates.FirstOrDefaultAsync(t => t.TemplateId == templateId, cancellationToken);
            if (template == null) return null;
            if ((template.IsDefault && !request.IsDefault) || (template.ExternshipLetter && !request.ExternshipLetter))
            {
                throw new InvalidOperationException(InUseMessage);
            }

            // Scheduled emails pick the one default template and the one externship letter template
            if (request.IsDefault || request.ExternshipLetter)
            {
                var others = await _context.ExternalEmailTemplates
                    .Where(t => t.TemplateId != template.TemplateId && (t.IsDefault || t.ExternshipLetter))
                    .ToListAsync(cancellationToken);
                foreach (var other in others)
                {
                    if (request.IsDefault) other.IsDefault = false;
                    if (request.ExternshipLetter) other.ExternshipLetter = false;
                }
            }

            ClinicalSchedulerMapper.ApplyEmailTemplate(request, template);
            if (template.Html)
            {
                template.Text = _sanitizer.Sanitize(template.Text);
                // [Required] accepts markup with no words, which would send a blank email
                var words = Regex.Replace(template.Text, "<[^>]*>|&nbsp;", " ", RegexOptions.None, TimeSpan.FromSeconds(1));
                if (string.IsNullOrWhiteSpace(words)) throw new InvalidOperationException("Enter a body.");
            }
            template.Label = request.Label.Trim();
            template.Modified = DateTime.Now;
            template.ModifiedBy = modifiedByMothraId;
            await _context.SaveOrConflictAsync(cancellationToken);
            return ToSafeDto(template);
        }

        // The editor renders HTML bodies as markup, and rows from VIPER 1 were never sanitized
        private EmailTemplateDto ToSafeDto(ExternalEmailTemplate template)
        {
            var dto = ClinicalSchedulerMapper.ToEmailTemplateDto(template);
            if (dto.Html) dto.Text = _sanitizer.Sanitize(dto.Text);
            return dto;
        }

        public async Task<bool> DeleteTemplateAsync(int templateId, CancellationToken cancellationToken = default)
        {
            var template = await _context.ExternalEmailTemplates.FirstOrDefaultAsync(t => t.TemplateId == templateId, cancellationToken);
            if (template == null) return false;
            if (template.IsDefault || template.ExternshipLetter)
            {
                // ColdFusion allows this, which leaves the scheduled emails without a template
                throw new InvalidOperationException(InUseMessage);
            }
            _context.ExternalEmailTemplates.Remove(template);
            await _context.SaveOrConflictAsync(cancellationToken);
            return true;
        }
    }
}
