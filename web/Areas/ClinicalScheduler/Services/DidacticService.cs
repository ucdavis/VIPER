using System.Data;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Classes.SQLContext;
using Viper.Classes.Utilities;
using Viper.Models.ClinicalScheduler;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public class DidacticService : IDidacticService
    {
        private const string AuditArea = "didactics";

        private readonly ClinicalSchedulerContext _context;
        private readonly CoursesContext _coursesContext;
        private readonly IScheduleAuditService _auditService;

        public DidacticService(ClinicalSchedulerContext context, CoursesContext coursesContext, IScheduleAuditService auditService)
        {
            _context = context;
            _coursesContext = coursesContext;
            _auditService = auditService;
        }

        public Task<List<PrimaryEmphasisDto>> GetPrimaryEmphasesAsync(CancellationToken cancellationToken = default) =>
            _context.PrimaryEmphases.AsNoTracking()
                .Where(e => e.Abbreviation != null && e.Abbreviation != "")
                .OrderBy(e => e.Name)
                .Select(e => new PrimaryEmphasisDto
                {
                    Abbreviation = (e.Abbreviation ?? "").Trim(),
                    Name = e.Name ?? e.Abbreviation ?? "",
                    EmphasisType = (e.EmphasisType ?? "").Trim(),
                })
                .ToListAsync(cancellationToken);

        public Task<List<DidacticDto>> GetDidacticsAsync(int gradYear, CancellationToken cancellationToken = default) =>
            ToDtos(_context.Didactics.Where(d => d.GradYear == gradYear).OrderBy(d => d.DidacticType).ThenBy(d => d.Name))
                .ToListAsync(cancellationToken);

        public async Task<List<DidacticCourseDto>> GetCoursesAsync(int gradYear, CancellationToken cancellationToken = default)
        {
            var terms = (await _context.WeekGradYears.AsNoTracking()
                    .Where(wg => wg.GradYear == gradYear)
                    .Select(wg => wg.Week.TermCode)
                    .Distinct()
                    .ToListAsync(cancellationToken))
                .Select(t => t.ToString())
                .ToList();
            var courses = await _coursesContext.Baseinfos.AsNoTracking()
                .Where(b => terms.Contains(b.BaseinfoTermCode) && b.BaseinfoSubjCode == "VET" && b.BaseinfoSeqNumb == "001")
                .OrderBy(b => b.BaseinfoCrseNumb).ThenBy(b => b.BaseinfoTermCode)
                .Select(b => new { b.BaseinfoTermCode, b.BaseinfoCrseNumb, b.BaseinfoTitle })
                .ToListAsync(cancellationToken);
            return courses.Select(c => new DidacticCourseDto
            {
                TermCode = int.Parse(c.BaseinfoTermCode),
                CourseNum = c.BaseinfoCrseNumb.Trim(),
                Title = c.BaseinfoTitle.Trim(),
            }).ToList();
        }

        public async Task<DidacticDto?> SaveDidacticAsync(int gradYear, int? id, SaveDidacticRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            // Unlike ColdFusion, only a new didactic is made active; an edit leaves the flag alone
            var didactic = id == null
                ? _context.Didactics.Add(new Didactic { GradYear = gradYear, Active = true }).Entity
                : await _context.Didactics.FirstOrDefaultAsync(d => d.DidacticId == id && d.GradYear == gradYear, cancellationToken);
            if (didactic == null) return null;

            var (startNum, endNum) = await WeekRange.ValidateAsync(_context, gradYear, request.StartWeekId, request.EndWeekId, cancellationToken);
            var requires = NullIfBlank(request.Requires);
            var requiresEmphasis = NullIfBlank(request.RequiresPrimaryEmphasis);
            await ValidateEmphasesAsync(requires, requiresEmphasis, request.ForcesClinicalEmphasisId, cancellationToken);

            ClinicalSchedulerMapper.ApplyDidactic(request, didactic);
            didactic.Name = request.Name.Trim();
            didactic.CourseNum = request.CourseNum.Trim();
            didactic.Requires = requires;
            didactic.RequiresPrimaryEmphasis = requiresEmphasis;
            Audit(gradYear, modifiedByMothraId, $"{(id == null ? "Added" : "Changed")} didactic {didactic.Name} for {gradYear}, weeks {startNum} - {endNum}.");
            await _context.SaveOrConflictAsync(cancellationToken);
            return await ToDtos(_context.Didactics.Where(d => d.DidacticId == didactic.DidacticId)).FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<bool> DeleteDidacticAsync(int gradYear, int id, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            // Serializable, so a student cannot choose the didactic between the check and the delete
            return await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                var didactic = await _context.Didactics.FirstOrDefaultAsync(d => d.DidacticId == id && d.GradYear == gradYear, ct);
                if (didactic == null) return false;
                // Unlike ColdFusion, which leaves the students' choices pointing at nothing
                if (await _context.StudentDidactics.AnyAsync(s => s.DidacticId == id, ct))
                {
                    throw new InvalidOperationException($"Students have chosen {didactic.Name}, so it cannot be deleted.");
                }
                _context.Didactics.Remove(didactic);
                Audit(gradYear, modifiedByMothraId, $"Deleted didactic {didactic.Name} from {gradYear}.");
                await _context.SaveOrConflictAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
        }

        private async Task ValidateEmphasesAsync(string? requires, string? requiresEmphasis, int? forcesClinicalEmphasisId, CancellationToken cancellationToken)
        {
            if (requires != null && !await _context.PrimaryEmphases.AnyAsync(e => e.EmphasisType == requires, cancellationToken))
            {
                throw new InvalidOperationException("The required emphasis type does not exist.");
            }
            if (requiresEmphasis != null && !await _context.PrimaryEmphases.AnyAsync(e => e.Abbreviation == requiresEmphasis, cancellationToken))
            {
                throw new InvalidOperationException("The required primary emphasis does not exist.");
            }
            if (forcesClinicalEmphasisId != null && !await _context.ClinicalEmphases.AnyAsync(e => e.ClinicalEmphasisId == forcesClinicalEmphasisId, cancellationToken))
            {
                throw new InvalidOperationException("The clinical emphasis does not exist.");
            }
        }

        private IQueryable<DidacticDto> ToDtos(IQueryable<Didactic> didactics) =>
            didactics.AsNoTracking().Select(d => new DidacticDto
            {
                DidacticId = d.DidacticId,
                Name = d.Name,
                CourseNum = d.CourseNum,
                DidacticType = d.DidacticType,
                NumWeeks = d.NumWeeks,
                StartWeekId = d.StartWeekId,
                EndWeekId = d.EndWeekId,
                // ColdFusion stores an empty string for none
                Requires = string.IsNullOrWhiteSpace(d.Requires) ? null : d.Requires.Trim(),
                RequiresPrimaryEmphasis = string.IsNullOrWhiteSpace(d.RequiresPrimaryEmphasis) ? null : d.RequiresPrimaryEmphasis.Trim(),
                ForcesClinicalEmphasisId = d.ForcesClinicalEmphasisId,
                StudentCount = _context.StudentDidactics.Count(s => s.DidacticId == d.DidacticId),
            });

        private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private void Audit(int gradYear, string modifiedByMothraId, string message) =>
            _auditService.AddAdminAudit(new AdminAudit
            {
                Area = AuditArea,
                GradYear = gradYear,
                Message = message,
                ModifiedBy = modifiedByMothraId,
            });
    }
}
