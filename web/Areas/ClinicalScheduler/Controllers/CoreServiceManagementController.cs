using Microsoft.AspNetCore.Mvc;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Core services of each clinical emphasis and the services that satisfy them
    /// </summary>
    [Route("api/clinicalscheduler/manage/core-services")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class CoreServiceManagementController : BaseClinicalSchedulerController
    {
        private readonly ICoreServiceManagementService _coreServices;

        public CoreServiceManagementController(
            ICoreServiceManagementService coreServices,
            IGradYearService gradYearService,
            ILogger<CoreServiceManagementController> logger)
            : base(gradYearService, logger)
        {
            _coreServices = coreServices;
        }

        [HttpGet("emphases")]
        [ProducesResponseType(typeof(List<ClinicalEmphasisDto>), 200)]
        public async Task<IActionResult> GetEmphases(CancellationToken cancellationToken = default) =>
            Ok(await _coreServices.GetEmphasesAsync(cancellationToken));

        [HttpGet]
        [ProducesResponseType(typeof(List<CoreServiceDto>), 200)]
        public async Task<IActionResult> GetCoreServices([FromQuery] int emphasisId, CancellationToken cancellationToken = default) =>
            Ok(await _coreServices.GetCoreServicesAsync(emphasisId, cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(CoreServiceDto), 200)]
        public Task<IActionResult> CreateCoreService([FromBody] SaveCoreServiceRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(async () => await _coreServices.CreateCoreServiceAsync(request, cancellationToken));

        [HttpPut("{coreId:int}")]
        [ProducesResponseType(typeof(CoreServiceDto), 200)]
        public Task<IActionResult> UpdateCoreService(int coreId, [FromBody] SaveCoreServiceRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(() => _coreServices.UpdateCoreServiceAsync(coreId, request, cancellationToken));

        [HttpDelete("{coreId:int}")]
        public Task<IActionResult> DeleteCoreService(int coreId, CancellationToken cancellationToken = default) =>
            NoContentOrNotFoundAsync(() => _coreServices.DeleteCoreServiceAsync(coreId, cancellationToken));
    }
}
