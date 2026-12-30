using Microsoft.AspNetCore.Mvc;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Rotations, their weekly preferences and grade modes. ColdFusion requires editRotations, which only Manage grants.
    /// </summary>
    [Route("api/clinicalscheduler/manage/rotations")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class RotationManagementController : BaseClinicalSchedulerController
    {
        private readonly IRotationManagementService _rotations;
        private readonly IUserHelper _userHelper;

        public RotationManagementController(
            IRotationManagementService rotations,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<RotationManagementController> logger)
            : base(gradYearService, logger)
        {
            _rotations = rotations;
            _userHelper = userHelper;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<ManagedRotationDto>), 200)]
        public async Task<IActionResult> GetRotations(CancellationToken cancellationToken = default) =>
            Ok(await _rotations.GetRotationsAsync(cancellationToken));

        [HttpGet("courses")]
        [ProducesResponseType(typeof(List<RotationCourseDto>), 200)]
        public async Task<IActionResult> GetCourses(CancellationToken cancellationToken = default) =>
            Ok(await _rotations.GetCoursesAsync(cancellationToken));

        [HttpGet("grade-modes/{gradYear:int}")]
        [ProducesResponseType(typeof(List<RotationGradeModesDto>), 200)]
        public async Task<IActionResult> GetGradeModes(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _rotations.GetGradeModesAsync(gradYear, cancellationToken));

        [HttpPost]
        [ProducesResponseType(typeof(ManagedRotationDto), 200)]
        public Task<IActionResult> CreateRotation([FromBody] SaveRotationRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(async () => await _rotations.CreateRotationAsync(request, cancellationToken));

        [HttpPut("{rotId:int}")]
        [ProducesResponseType(typeof(ManagedRotationDto), 200)]
        public Task<IActionResult> UpdateRotation(int rotId, [FromBody] SaveRotationRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(() => _rotations.UpdateRotationAsync(rotId, request, cancellationToken));

        [HttpGet("{rotId:int}/weekly-prefs/{gradYear:int}")]
        [ProducesResponseType(typeof(RotationWeeklyPrefsDto), 200)]
        public async Task<IActionResult> GetWeeklyPrefs(int rotId, int gradYear, CancellationToken cancellationToken = default)
        {
            var prefs = await _rotations.GetWeeklyPrefsAsync(rotId, gradYear, cancellationToken);
            return prefs == null ? NotFound("That rotation does not exist. Choose one from the list.") : Ok(prefs);
        }

        [HttpPut("{rotId:int}/weekly-prefs/{gradYear:int}")]
        [ProducesResponseType(typeof(RotationWeeklyPrefsDto), 200)]
        public Task<IActionResult> UpdateWeeklyPrefs(int rotId, int gradYear, [FromBody] UpdateWeeklyPrefsRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _rotations.UpdateWeeklyPrefsAsync(rotId, gradYear, request, user, cancellationToken));

        [HttpPut("{rotId:int}/weekly-prefs/{gradYear:int}/grade-mode")]
        [ProducesResponseType(typeof(RotationWeeklyPrefsDto), 200)]
        public Task<IActionResult> SetRotationGradeMode(int rotId, int gradYear, [FromBody] SetGradeModeRequest request, CancellationToken cancellationToken = default)
        {
            if (request.GradeMode == null) return Task.FromResult<IActionResult>(BadRequest("Choose a grade mode."));
            return OkOrNotFoundAsUserAsync(_userHelper, user => _rotations.SetRotationGradeModeAsync(rotId, gradYear, request.GradeMode, user, cancellationToken));
        }

        [HttpPut("{rotId:int}/weekly-prefs/{gradYear:int}/blocks/{startWeekId:int}/grade-mode")]
        [ProducesResponseType(typeof(RotationWeeklyPrefsDto), 200)]
        public Task<IActionResult> SetBlockGradeMode(int rotId, int gradYear, int startWeekId, [FromBody] SetGradeModeRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _rotations.SetBlockGradeModeAsync(rotId, gradYear, startWeekId, request.GradeMode, user, cancellationToken));
    }
}
