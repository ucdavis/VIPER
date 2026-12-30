using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Services and their chiefs. ColdFusion requires editServices, which only Manage grants.
    /// </summary>
    [Route("api/clinicalscheduler/manage/services")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class ServiceManagementController : BaseClinicalSchedulerController
    {
        private readonly IServiceManagementService _services;
        private readonly IUserHelper _userHelper;

        public ServiceManagementController(
            IServiceManagementService services,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<ServiceManagementController> logger)
            : base(gradYearService, logger)
        {
            _services = services;
            _userHelper = userHelper;
        }

        /// <summary>All services, or only the active or inactive ones, without their descriptions and equipment</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ManagedServiceSummaryDto>), 200)]
        public async Task<IActionResult> GetServices([FromQuery] bool? active = null, CancellationToken cancellationToken = default) =>
            Ok(await _services.GetServicesAsync(active, cancellationToken));

        /// <summary>RAPS permission names, so the page can warn about one that does not exist</summary>
        [HttpGet("edit-permissions")]
        [ProducesResponseType(typeof(List<string>), 200)]
        public async Task<IActionResult> GetEditPermissions([FromServices] RAPSContext raps, CancellationToken cancellationToken = default) =>
            Ok(await raps.TblPermissions.AsNoTracking()
                .Where(p => p.Permission.StartsWith("SVMSecure"))
                .Select(p => p.Permission)
                .ToListAsync(cancellationToken));

        [HttpGet("{serviceId:int}")]
        [ProducesResponseType(typeof(ManagedServiceDto), 200)]
        public async Task<IActionResult> GetService(int serviceId, CancellationToken cancellationToken = default)
        {
            var service = await _services.GetServiceAsync(serviceId, cancellationToken);
            return service == null ? NotFound() : Ok(service);
        }

        [HttpPost]
        [ProducesResponseType(typeof(ManagedServiceDto), 200)]
        public async Task<IActionResult> CreateService([FromBody] SaveServiceRequest request, CancellationToken cancellationToken = default)
        {
            var user = _userHelper.GetCurrentUser();
            if (user == null) return Unauthorized();
            return Ok(await _services.CreateServiceAsync(request, user.MothraId, cancellationToken));
        }

        [HttpPut("{serviceId:int}")]
        [ProducesResponseType(typeof(ManagedServiceDto), 200)]
        public Task<IActionResult> UpdateService(int serviceId, [FromBody] SaveServiceRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _services.UpdateServiceAsync(serviceId, request, user, cancellationToken));

        /// <summary>Deletes an unused service; one with rotations or student requests is made inactive.</summary>
        [HttpDelete("{serviceId:int}")]
        [ProducesResponseType(typeof(string), 200)] // "Deleted" or "Inactivated"
        public async Task<IActionResult> DeleteService(int serviceId, CancellationToken cancellationToken = default)
        {
            var result = await _services.DeleteServiceAsync(serviceId, cancellationToken);
            return result == ServiceDeleteResult.NotFound ? NotFound() : Ok(result.ToString());
        }

        [HttpPost("{serviceId:int}/chiefs")]
        [ProducesResponseType(typeof(ManagedServiceDto), 200)]
        public Task<IActionResult> AddChief(int serviceId, [FromBody] AddServiceChiefRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(() => _services.AddChiefAsync(serviceId, request.Email, cancellationToken));

        [HttpDelete("{serviceId:int}/chiefs/{chiefId:int}")]
        [ProducesResponseType(typeof(ManagedServiceDto), 200)]
        public async Task<IActionResult> RemoveChief(int serviceId, int chiefId, CancellationToken cancellationToken = default)
        {
            var service = await _services.RemoveChiefAsync(serviceId, chiefId, cancellationToken);
            return service == null ? NotFound() : Ok(service);
        }
    }
}
