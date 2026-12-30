using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.Utilities;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Grad year settings, creating the next grad year, and managing a year's weeks.
    /// ColdFusion gates these pages with checks that only Manage passes; Admin is allowed as everywhere else.
    /// </summary>
    [Route("api/clinicalscheduler/years")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class YearSettingsController : BaseClinicalSchedulerController
    {
        private readonly IYearSettingsService _yearSettingsService;
        private readonly IUserHelper _userHelper;

        public YearSettingsController(
            IYearSettingsService yearSettingsService,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<YearSettingsController> logger)
            : base(gradYearService, logger)
        {
            _yearSettingsService = yearSettingsService;
            _userHelper = userHelper;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<YearSettingsDto>), 200)]
        public async Task<IActionResult> GetYears(CancellationToken cancellationToken = default) =>
            Ok(await _yearSettingsService.GetYearsAsync(cancellationToken));

        [HttpGet("{gradYear:int}/expected")]
        [ProducesResponseType(typeof(ExpectedYearSettingsDto), 200)]
        public async Task<IActionResult> GetExpected(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _yearSettingsService.GetExpectedAsync(gradYear, cancellationToken));

        [HttpPut("{gradYear:int}")]
        [ProducesResponseType(typeof(YearSettingsDto), 200)]
        public async Task<IActionResult> UpdateYear(int gradYear, [FromBody] UpdateYearSettingsRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var year = await _yearSettingsService.UpdateYearAsync(gradYear, request, cancellationToken);
                if (year == null) return NotFound();
                _logger.LogInformation("Grad year {GradYear} settings updated", LogSanitizer.SanitizeYear(gradYear));
                return Ok(year);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("rollover")]
        [ProducesResponseType(typeof(RolloverResultDto), 200)]
        public async Task<IActionResult> Rollover([FromBody] RolloverRequest request, CancellationToken cancellationToken = default)
        {
            var user = _userHelper.GetCurrentUser();
            if (user == null) return Unauthorized();
            try
            {
                var result = await _yearSettingsService.RolloverAsync(request, user.MothraId, cancellationToken);
                _logger.LogInformation("Grad year {GradYear} created: {WeeksCreated} weeks created, {WeeksReused} reused",
                    LogSanitizer.SanitizeYear(result.GradYear), result.WeeksCreated, result.WeeksReused);
                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Grad year rollover to {GradYear} failed", LogSanitizer.SanitizeYear(request.NewGradYear));
                return Conflict("The new grad year could not be saved. Nothing was changed.");
            }
        }

        [HttpGet("{gradYear:int}/weeks")]
        [ProducesResponseType(typeof(List<ManagedWeekDto>), 200)]
        public async Task<IActionResult> GetWeeks(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _yearSettingsService.GetWeeksAsync(gradYear, cancellationToken));

        [HttpPut("{gradYear:int}/weeks/{weekId:int}")]
        [ProducesResponseType(typeof(ManagedWeekDto), 200)]
        public async Task<IActionResult> UpdateWeek(int gradYear, int weekId, [FromBody] UpdateWeekRequest request, CancellationToken cancellationToken = default)
        {
            try
            {
                var week = await _yearSettingsService.UpdateWeekAsync(gradYear, weekId, request, cancellationToken);
                return week == null ? NotFound() : Ok(week);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
