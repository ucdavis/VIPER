using Microsoft.AspNetCore.Mvc;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Didactic blocks and secondary emphases students can choose in a grad year
    /// </summary>
    [Route("api/clinicalscheduler/manage/didactics")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class DidacticController : BaseClinicalSchedulerController
    {
        private readonly IDidacticService _didactics;
        private readonly IUserHelper _userHelper;

        public DidacticController(
            IDidacticService didactics,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<DidacticController> logger)
            : base(gradYearService, logger)
        {
            _didactics = didactics;
            _userHelper = userHelper;
        }

        [HttpGet("primary-emphases")]
        [ProducesResponseType(typeof(List<PrimaryEmphasisDto>), 200)]
        public async Task<IActionResult> GetPrimaryEmphases(CancellationToken cancellationToken = default) =>
            Ok(await _didactics.GetPrimaryEmphasesAsync(cancellationToken));

        [HttpGet("{gradYear:int}")]
        [ProducesResponseType(typeof(List<DidacticDto>), 200)]
        public async Task<IActionResult> GetDidactics(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _didactics.GetDidacticsAsync(gradYear, cancellationToken));

        [HttpGet("{gradYear:int}/courses")]
        [ProducesResponseType(typeof(List<DidacticCourseDto>), 200)]
        public async Task<IActionResult> GetCourses(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _didactics.GetCoursesAsync(gradYear, cancellationToken));

        [HttpPost("{gradYear:int}")]
        [ProducesResponseType(typeof(DidacticDto), 200)]
        public Task<IActionResult> CreateDidactic(int gradYear, [FromBody] SaveDidacticRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _didactics.SaveDidacticAsync(gradYear, null, request, user, cancellationToken));

        [HttpPut("{gradYear:int}/{id:int}")]
        [ProducesResponseType(typeof(DidacticDto), 200)]
        public Task<IActionResult> UpdateDidactic(int gradYear, int id, [FromBody] SaveDidacticRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _didactics.SaveDidacticAsync(gradYear, id, request, user, cancellationToken));

        [HttpDelete("{gradYear:int}/{id:int}")]
        public async Task<IActionResult> DeleteDidactic(int gradYear, int id, CancellationToken cancellationToken = default)
        {
            var user = _userHelper.GetCurrentUser();
            if (user == null) return Unauthorized();
            return await NoContentOrNotFoundAsync(() => _didactics.DeleteDidacticAsync(gradYear, id, user.MothraId, cancellationToken));
        }
    }
}
