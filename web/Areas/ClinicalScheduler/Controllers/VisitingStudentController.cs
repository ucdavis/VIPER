using Microsoft.AspNetCore.Mvc;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Areas.ClinicalScheduler.Services;
using Web.Authorization;

namespace Viper.Areas.ClinicalScheduler.Controllers
{
    /// <summary>
    /// Visiting students of a grad year: visitors with UC Davis accounts and external students without
    /// </summary>
    [Route("api/clinicalscheduler/manage/visiting-students")]
    [ApiController]
    [Permission(Allow = ClinicalSchedulePermissions.Manage + "," + ClinicalSchedulePermissions.Admin)]
    public class VisitingStudentController : BaseClinicalSchedulerController
    {
        private readonly IVisitingStudentService _visiting;
        private readonly IUserHelper _userHelper;

        public VisitingStudentController(
            IVisitingStudentService visiting,
            IUserHelper userHelper,
            IGradYearService gradYearService,
            ILogger<VisitingStudentController> logger)
            : base(gradYearService, logger)
        {
            _visiting = visiting;
            _userHelper = userHelper;
        }

        [HttpGet("people")]
        [ProducesResponseType(typeof(List<PersonOptionDto>), 200)]
        public async Task<IActionResult> SearchPeople([FromQuery] string search = "", CancellationToken cancellationToken = default) =>
            Ok(await _visiting.SearchPeopleAsync(search, cancellationToken));

        [HttpGet("{gradYear:int}/visitors")]
        [ProducesResponseType(typeof(List<VisitorDto>), 200)]
        public async Task<IActionResult> GetVisitors(int gradYear, CancellationToken cancellationToken = default) =>
            Ok(await _visiting.GetVisitorsAsync(gradYear, cancellationToken));

        [HttpPost("{gradYear:int}/visitors")]
        [ProducesResponseType(typeof(VisitorDto), 200)]
        public Task<IActionResult> AddVisitor(int gradYear, [FromBody] SaveVisitorRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, async user => await _visiting.AddVisitorAsync(gradYear, request, user, cancellationToken));

        [HttpPut("{gradYear:int}/visitors/{id:int}")]
        [ProducesResponseType(typeof(VisitorDto), 200)]
        public Task<IActionResult> UpdateVisitor(int gradYear, int id, [FromBody] SaveVisitorRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _visiting.UpdateVisitorAsync(gradYear, id, request, user, cancellationToken));

        [HttpDelete("{gradYear:int}/visitors/{id:int}")]
        public async Task<IActionResult> RemoveVisitor(int gradYear, int id, CancellationToken cancellationToken = default)
        {
            var user = _userHelper.GetCurrentUser();
            if (user == null) return Unauthorized();
            return await NoContentOrNotFoundAsync(() => _visiting.RemoveVisitorAsync(gradYear, id, user.MothraId, cancellationToken));
        }

        [HttpGet("{gradYear:int}/external-students")]
        [ProducesResponseType(typeof(List<ExternalStudentDto>), 200)]
        public async Task<IActionResult> GetExternalStudents(int gradYear, [FromQuery] bool includePromoted = false, CancellationToken cancellationToken = default) =>
            Ok(await _visiting.GetExternalStudentsAsync(gradYear, includePromoted, cancellationToken));

        [HttpPost("{gradYear:int}/external-students")]
        [ProducesResponseType(typeof(ExternalStudentDto), 200)]
        public Task<IActionResult> CreateExternalStudent(int gradYear, [FromBody] SaveExternalStudentRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(() => _visiting.SaveExternalStudentAsync(gradYear, null, request, cancellationToken));

        [HttpPut("{gradYear:int}/external-students/{id:int}")]
        [ProducesResponseType(typeof(ExternalStudentDto), 200)]
        public Task<IActionResult> UpdateExternalStudent(int gradYear, int id, [FromBody] SaveExternalStudentRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsync(() => _visiting.SaveExternalStudentAsync(gradYear, id, request, cancellationToken));

        [HttpDelete("{gradYear:int}/external-students/{id:int}")]
        public Task<IActionResult> DeleteExternalStudent(int gradYear, int id, CancellationToken cancellationToken = default) =>
            NoContentOrNotFoundAsync(() => _visiting.DeleteExternalStudentAsync(gradYear, id, cancellationToken));

        [HttpPost("{gradYear:int}/external-students/{id:int}/promote")]
        [ProducesResponseType(typeof(ExternalStudentDto), 200)]
        public Task<IActionResult> Promote(int gradYear, int id, [FromBody] PromoteExternalStudentRequest request, CancellationToken cancellationToken = default) =>
            OkOrNotFoundAsUserAsync(_userHelper, user => _visiting.PromoteAsync(gradYear, id, request.CampusEmail, user, cancellationToken));
    }
}
