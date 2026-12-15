using Microsoft.AspNetCore.Mvc;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Email templates for external evaluations and welcome letters. ColdFusion's page has no permission check;
    /// here it needs Manage or Admin like every other management page.
    /// </summary>
    [Route("api/clinicalscheduler/manage/templates")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class EmailTemplateController : BaseClinicalSchedulerController
    {
        private readonly IEmailTemplateService _templates;
        private readonly IUserHelper _userHelper;

        public EmailTemplateController(
            IEmailTemplateService templates,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<EmailTemplateController> logger)
            : base(gradYearService, logger)
        {
            _templates = templates;
            _userHelper = userHelper;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<EmailTemplateDto>), 200)]
        public async Task<IActionResult> GetTemplates(CancellationToken cancellationToken = default) =>
            Ok(await _templates.GetTemplatesAsync(cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(EmailTemplateDto), 200)]
        public Task<IActionResult> CreateTemplate([FromBody] SaveEmailTemplateRequest request, CancellationToken cancellationToken = default) =>
            Save(null, request, cancellationToken);

        [HttpPut("{templateId:int}")]
        [ProducesResponseType(typeof(EmailTemplateDto), 200)]
        public Task<IActionResult> UpdateTemplate(int templateId, [FromBody] SaveEmailTemplateRequest request, CancellationToken cancellationToken = default) =>
            Save(templateId, request, cancellationToken);

        [HttpDelete("{templateId:int}")]
        public Task<IActionResult> DeleteTemplate(int templateId, CancellationToken cancellationToken = default) =>
            NoContentOrNotFoundAsync(() => _templates.DeleteTemplateAsync(templateId, cancellationToken));

        private Task<IActionResult> Save(int? templateId, SaveEmailTemplateRequest request, CancellationToken cancellationToken) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _templates.SaveTemplateAsync(templateId, request, user, cancellationToken));
    }
}
