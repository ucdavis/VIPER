using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.Utilities;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Read-only access to the schedule-change audit log. Replaces the legacy
    /// "Schedule Changes Audit log" page and is gated by the same Manage permission.
    /// </summary>
    [Route("api/clinicalscheduler/audit")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class ScheduleAuditController : BaseClinicalSchedulerController
    {
        private readonly IScheduleAuditService _auditService;
        private readonly IAuditViewerService _viewerService;

        public ScheduleAuditController(
            IScheduleAuditService auditService,
            IAuditViewerService viewerService,
            IGradYearService gradYearService,
            ILogger<ScheduleAuditController> logger)
            : base(gradYearService, logger)
        {
            _auditService = auditService;
            _viewerService = viewerService;
        }

        /// <summary>Student request audit log (selection requests), newest first.</summary>
        [HttpGet("requests")]
        [ProducesResponseType(typeof(List<RequestAuditEntryDto>), 200)]
        public async Task<IActionResult> GetRequestAudit(
            [FromQuery] string? section = null,
            [FromQuery] string? student = null,
            [FromQuery] string? modifiedBy = null,
            [FromQuery] string? search = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            CancellationToken cancellationToken = default) =>
            Ok(await _viewerService.GetRequestAuditAsync(
                new RequestAuditFilter(section, student, modifiedBy, search, from, to), cancellationToken));

        /// <summary>Filter options for the request audit log.</summary>
        [HttpGet("requests/options")]
        public async Task<IActionResult> GetRequestAuditOptions(CancellationToken cancellationToken = default) =>
            Ok(new
            {
                sections = await _viewerService.GetRequestAuditSectionsAsync(cancellationToken),
                students = await _viewerService.GetRequestAuditPeopleAsync(modifiers: false, cancellationToken),
                modifiers = await _viewerService.GetRequestAuditPeopleAsync(modifiers: true, cancellationToken),
            });

        /// <summary>Management-tool audit log (grade mode and similar), newest first.</summary>
        [HttpGet("admin")]
        [ProducesResponseType(typeof(List<AdminAuditEntryDto>), 200)]
        public async Task<IActionResult> GetAdminAudit(
            [FromQuery] string? area = null,
            [FromQuery] int? rotationId = null,
            [FromQuery] string? modifiedBy = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            CancellationToken cancellationToken = default) =>
            Ok(await _viewerService.GetAdminAuditAsync(
                new AdminAuditFilter(area, rotationId, modifiedBy, from, to), cancellationToken));

        /// <summary>Filter options for the admin audit log.</summary>
        [HttpGet("admin/options")]
        public async Task<IActionResult> GetAdminAuditOptions(CancellationToken cancellationToken = default) =>
            Ok(new
            {
                areas = await _viewerService.GetAdminAuditAreasAsync(cancellationToken),
                modifiers = await _viewerService.GetAdminAuditModifiersAsync(cancellationToken),
                rotations = await _viewerService.GetAdminAuditRotationsAsync(cancellationToken),
            });

        /// <summary>Externship request audit log, newest first.</summary>
        [HttpGet("external-requests")]
        [ProducesResponseType(typeof(List<ExternalRequestAuditEntryDto>), 200)]
        public async Task<IActionResult> GetExternalRequestAudit(
            [FromQuery] int? gradYear = null,
            [FromQuery] string? area = null,
            [FromQuery(Name = "action")] string? auditAction = null,
            [FromQuery] string? student = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            CancellationToken cancellationToken = default) =>
            Ok(await _viewerService.GetExternalRequestAuditAsync(
                new ExternalRequestAuditFilter(gradYear, area, auditAction, student, from, to), cancellationToken));

        /// <summary>Filter options for the externship request audit log.</summary>
        [HttpGet("external-requests/options")]
        public async Task<IActionResult> GetExternalRequestAuditOptions(
            [FromQuery] int? gradYear = null,
            CancellationToken cancellationToken = default) =>
            Ok(new
            {
                actions = await _viewerService.GetExternalRequestAuditActionsAsync(cancellationToken),
                students = await _viewerService.GetExternalRequestAuditStudentsAsync(gradYear, cancellationToken),
            });

        /// <summary>
        /// Get the filtered audit log for a grad year (defaults to the current grad year).
        /// </summary>
        /// <param name="year">Grad year; defaults to the current grad year when omitted</param>
        /// <param name="rotationId">Optional rotation filter</param>
        /// <param name="termCode">Optional term (semester) filter, scoped to the grad year</param>
        /// <param name="person">Optional MothraID of the affected student/clinician</param>
        /// <param name="modifiedBy">Optional MothraID of the user who made the change</param>
        /// <param name="area">Optional area filter (Students / Clinicians)</param>
        /// <param name="from">Optional inclusive lower bound on the change date</param>
        /// <param name="to">Optional inclusive upper bound on the change date</param>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet]
        [ProducesResponseType(typeof(List<AuditLogEntryDto>), 200)]
        public async Task<IActionResult> GetAuditLog(
            [FromQuery] int? year = null,
            [FromQuery] int? rotationId = null,
            [FromQuery] int? termCode = null,
            [FromQuery] string? person = null,
            [FromQuery] string? modifiedBy = null,
            [FromQuery] string? area = null,
            [FromQuery] DateTime? from = null,
            [FromQuery] DateTime? to = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var gradYear = await GetTargetYearAsync(year);
                var log = await _auditService.GetAuditLogAsync(
                    gradYear, rotationId, termCode, person, modifiedBy, area, from, to, cancellationToken);
                return Ok(log);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit log for year {Year}", LogSanitizer.SanitizeYear(year));
                return StatusCode(500, "An error occurred while retrieving the audit log");
            }
        }

        /// <summary>
        /// Get the terms (semesters) within a grad year, for the audit trail "Term" filter.
        /// </summary>
        /// <param name="year">Grad year; defaults to the current grad year when omitted</param>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet("terms")]
        [ProducesResponseType(typeof(List<AuditTermDto>), 200)]
        public async Task<IActionResult> GetTerms(
            [FromQuery] int? year = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var gradYear = await GetTargetYearAsync(year);
                var terms = await _auditService.GetAuditTermsAsync(gradYear, cancellationToken);
                return Ok(terms);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit terms for year {Year}", LogSanitizer.SanitizeYear(year));
                return StatusCode(500, "An error occurred while retrieving the terms");
            }
        }

        /// <summary>
        /// Get the distinct users who have made audited schedule changes, for the "Modified By" filter.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet("modifiers")]
        [ProducesResponseType(typeof(List<AuditModifierDto>), 200)]
        public async Task<IActionResult> GetModifiers(CancellationToken cancellationToken = default)
        {
            try
            {
                var modifiers = await _auditService.GetAuditModifiersAsync(cancellationToken);
                return Ok(modifiers);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit log modifiers");
                return StatusCode(500, "An error occurred while retrieving the audit modifiers");
            }
        }

        /// <summary>
        /// Get the distinct affected students/clinicians in the audit trail, for the "Person" filter.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet("persons")]
        [ProducesResponseType(typeof(List<AuditModifierDto>), 200)]
        public async Task<IActionResult> GetPersons(CancellationToken cancellationToken = default)
        {
            try
            {
                var persons = await _auditService.GetAuditPersonsAsync(cancellationToken);
                return Ok(persons);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit log persons");
                return StatusCode(500, "An error occurred while retrieving the audited persons");
            }
        }

        /// <summary>
        /// Get the audit trail for a single rotation + week (inline per-week audit popover,
        /// Schedule-by-Rotation grid).
        /// </summary>
        /// <param name="rotationId">Rotation the week belongs to</param>
        /// <param name="weekId">Week to scope the history to</param>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet("rotation-week")]
        [ProducesResponseType(typeof(List<AuditLogEntryDto>), 200)]
        public async Task<IActionResult> GetRotationWeekHistory(
            [FromQuery] int rotationId,
            [FromQuery] int weekId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (rotationId <= 0)
                {
                    return BadRequest("A valid rotation is required.");
                }

                if (weekId <= 0)
                {
                    return BadRequest("A valid week is required.");
                }

                var history = await _auditService.GetRotationWeekAuditAsync(rotationId, weekId, cancellationToken);
                return Ok(history);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit history for rotation {RotationId}, week {WeekId}", rotationId, weekId);
                return StatusCode(500, "An error occurred while retrieving the week's audit trail");
            }
        }

        /// <summary>
        /// Get the audit trail for a single clinician + week across all rotations (inline
        /// per-week audit popover, Schedule-by-Clinician grid).
        /// </summary>
        /// <param name="mothraId">MothraID of the affected clinician</param>
        /// <param name="weekId">Week to scope the history to</param>
        /// <param name="cancellationToken">Cancellation token</param>
        [HttpGet("clinician-week")]
        [ProducesResponseType(typeof(List<AuditLogEntryDto>), 200)]
        public async Task<IActionResult> GetClinicianWeekHistory(
            [FromQuery] string mothraId,
            [FromQuery] int weekId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(mothraId))
                {
                    return BadRequest("A clinician (mothraId) is required.");
                }

                if (weekId <= 0)
                {
                    return BadRequest("A valid week is required.");
                }

                var history = await _auditService.GetClinicianWeekAuditAsync(mothraId, weekId, cancellationToken);
                return Ok(history);
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving audit history for clinician {MothraId}, week {WeekId}", LogSanitizer.SanitizeString(mothraId), weekId);
                return StatusCode(500, "An error occurred while retrieving the week's audit trail");
            }
        }
    }
}
