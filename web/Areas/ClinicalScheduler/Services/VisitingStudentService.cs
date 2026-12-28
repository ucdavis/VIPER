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
    public class VisitingStudentService : IVisitingStudentService
    {
        private const string AuditArea = "visitingStudents";
        private const int MaxSearchResults = 25;
        private const int MinSearchLength = 2;

        private readonly ClinicalSchedulerContext _context;
        private readonly IScheduleAuditService _auditService;

        public VisitingStudentService(ClinicalSchedulerContext context, IScheduleAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        public async Task<List<PersonOptionDto>> SearchPeopleAsync(string search, CancellationToken cancellationToken = default)
        {
            var term = search.Trim();
            if (term.Length < MinSearchLength) return [];
            return await _context.Persons.AsNoTracking()
                .Where(p => p.PersonDisplayFullName.Contains(term) || p.IdsMailId == term || p.IdsMothraId == term)
                .OrderBy(p => p.PersonDisplayLastName).ThenBy(p => p.PersonDisplayFirstName)
                .Take(MaxSearchResults)
                .Select(p => new PersonOptionDto { MothraId = p.IdsMothraId, FullName = p.PersonDisplayFullName, MailId = p.IdsMailId })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<VisitorDto>> GetVisitorsAsync(int gradYear, CancellationToken cancellationToken = default)
        {
            // Left joins: unlike ColdFusion, a visitor missing from AAUD or with an off-year week still shows
            var weeks = _context.WeekGradYears.Where(wg => wg.GradYear == gradYear);
            var visitors = await (
                    from v in _context.Visitors.AsNoTracking()
                    where v.GradYear == gradYear
                    join p in _context.Persons on v.MothraId equals p.IdsMothraId into people
                    from p in people.DefaultIfEmpty()
                    join s in weeks on v.StartWeekId equals s.WeekId into starts
                    from s in starts.DefaultIfEmpty()
                    join e in weeks on v.EndWeekId equals e.WeekId into ends
                    from e in ends.DefaultIfEmpty()
                    select new VisitorDto
                    {
                        Id = v.Id,
                        MothraId = v.MothraId,
                        FullName = p != null ? p.PersonDisplayFullName : v.MothraId,
                        StartWeekId = v.StartWeekId,
                        EndWeekId = v.EndWeekId,
                        StartWeekNum = s != null ? s.WeekNum : null,
                        EndWeekNum = e != null ? e.WeekNum : null,
                    })
                .ToListAsync(cancellationToken);
            return visitors.OrderBy(v => v.FullName, StringComparer.OrdinalIgnoreCase).ThenBy(v => v.MothraId, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public async Task<VisitorDto?> AddVisitorAsync(int gradYear, SaveVisitorRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var mothraId = request.MothraId?.Trim();
            if (string.IsNullOrEmpty(mothraId)) throw new InvalidOperationException("Choose a person to add as a visitor.");
            var name = await PersonNameAsync(mothraId, cancellationToken)
                ?? throw new InvalidOperationException("That person was not found.");
            // Serializable, so two adds of the same person cannot both pass the duplicate check
            var visitor = await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                if (await _context.Visitors.AnyAsync(v => v.GradYear == gradYear && v.MothraId == mothraId, ct))
                {
                    throw new InvalidOperationException($"{name} is already a visitor in {gradYear}.");
                }
                var (startNum, endNum) = await ValidateWeeksAsync(gradYear, request.StartWeekId, request.EndWeekId, ct);

                var added = new Visitor
                {
                    MothraId = mothraId,
                    GradYear = gradYear,
                    StartWeekId = request.StartWeekId,
                    EndWeekId = request.EndWeekId,
                    AddUser = modifiedByMothraId,
                    AddDate = DateTime.Now,
                };
                _context.Visitors.Add(added);
                Audit(gradYear, mothraId, modifiedByMothraId, $"Added visitor {name} for {gradYear} weeks {startNum} - {endNum}.");
                await _context.SaveChangesAsync(ct);
                return added;
            }, IsolationLevel.Serializable, cancellationToken);
            // Null when another request removed the visitor since the save
            return (await GetVisitorsAsync(gradYear, cancellationToken)).FirstOrDefault(v => v.Id == visitor.Id);
        }

        public async Task<VisitorDto?> UpdateVisitorAsync(int gradYear, int id, SaveVisitorRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var visitor = await _context.Visitors.FirstOrDefaultAsync(v => v.Id == id && v.GradYear == gradYear, cancellationToken);
            if (visitor == null) return null;
            var (startNum, endNum) = await ValidateWeeksAsync(gradYear, request.StartWeekId, request.EndWeekId, cancellationToken);
            var name = await PersonNameAsync(visitor.MothraId, cancellationToken) ?? visitor.MothraId;
            visitor.StartWeekId = request.StartWeekId;
            visitor.EndWeekId = request.EndWeekId;
            visitor.ModifyUser = modifiedByMothraId;
            visitor.ModifyDate = DateTime.Now;
            Audit(gradYear, visitor.MothraId, modifiedByMothraId, $"Changed visitor {name} for {gradYear} to weeks {startNum} - {endNum}.");
            await _context.SaveOrConflictAsync(cancellationToken);
            return (await GetVisitorsAsync(gradYear, cancellationToken)).FirstOrDefault(v => v.Id == id);
        }

        public async Task<bool> RemoveVisitorAsync(int gradYear, int id, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var visitor = await _context.Visitors.FirstOrDefaultAsync(v => v.Id == id && v.GradYear == gradYear, cancellationToken);
            if (visitor == null) return false;
            var name = await PersonNameAsync(visitor.MothraId, cancellationToken) ?? visitor.MothraId;
            _context.Visitors.Remove(visitor);
            Audit(gradYear, visitor.MothraId, modifiedByMothraId, $"Removed visitor {name} from {gradYear}.");
            await _context.SaveOrConflictAsync(cancellationToken);
            return true;
        }

        public Task<List<ExternalStudentDto>> GetExternalStudentsAsync(int gradYear, bool includePromoted, CancellationToken cancellationToken = default) =>
            ToDtos(_context.ExternalStudents
                    .Where(s => s.GradYear == gradYear && (includePromoted || s.MothraId == null))
                    .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ThenBy(s => s.Email))
                .ToListAsync(cancellationToken);

        public async Task<ExternalStudentDto?> SaveExternalStudentAsync(int gradYear, int? id, SaveExternalStudentRequest request, CancellationToken cancellationToken = default)
        {
            var student = id == null
                ? _context.ExternalStudents.Add(new ExternalStudent { GradYear = gradYear }).Entity
                : await _context.ExternalStudents.FirstOrDefaultAsync(s => s.ExternalStudentId == id && s.GradYear == gradYear, cancellationToken);
            if (student == null) return null;
            // Its weeks were copied to the visitor, which is what to change now
            if (student.MothraId != null) throw new InvalidOperationException("This student has already been promoted. Change their visitor weeks instead.");

            if ((request.StartWeekId == null) != (request.EndWeekId == null))
            {
                throw new InvalidOperationException("Choose both a start and an end week, or neither.");
            }
            if (request.StartWeekId is { } start && request.EndWeekId is { } end)
            {
                await ValidateWeeksAsync(gradYear, start, end, cancellationToken);
            }

            // Unlike ColdFusion, an edit keeps the student's grad year
            ClinicalSchedulerMapper.ApplyExternalStudent(request, student);
            student.FirstName = request.FirstName.Trim();
            student.LastName = request.LastName.Trim();
            student.Email = request.Email.Trim();
            await _context.SaveOrConflictAsync(cancellationToken);
            return await GetExternalStudentAsync(student.ExternalStudentId, cancellationToken);
        }

        public async Task<bool> DeleteExternalStudentAsync(int gradYear, int id, CancellationToken cancellationToken = default)
        {
            var student = await _context.ExternalStudents.FirstOrDefaultAsync(s => s.ExternalStudentId == id && s.GradYear == gradYear, cancellationToken);
            if (student == null) return false;
            // A list opened before the promotion still offers Delete
            if (student.MothraId != null) throw new InvalidOperationException("This student has already been promoted, so they cannot be deleted.");
            if (await _context.StudentSchedules.AnyAsync(s => s.ExternalStudentId == id, cancellationToken))
            {
                throw new InvalidOperationException($"{student.FirstName} {student.LastName} is on the schedule. Remove their rotations first.");
            }
            _context.ExternalStudents.Remove(student);
            await _context.SaveOrConflictAsync(cancellationToken);
            return true;
        }

        public async Task<ExternalStudentDto?> PromoteAsync(int gradYear, int id, string campusEmail, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var student = await _context.ExternalStudents.FirstOrDefaultAsync(s => s.ExternalStudentId == id && s.GradYear == gradYear, cancellationToken);
            if (student == null) return null;
            if (student.MothraId != null) throw new InvalidOperationException("This student has already been promoted.");

            var mothraId = await CampusEmail.FindMothraIdAsync(_context, campusEmail, cancellationToken)
                ?? throw new InvalidOperationException("Could not find a person with that UC Davis email. Make sure the student has been added to VIPER.");

            // Serializable, so an add of the same person cannot slip in between the check and the save
            await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                // Read again inside the transaction, so an edit of the weeks just before cannot be missed
                await _context.Entry(student).ReloadAsync(ct);
                // Reload detaches a row deleted since, keeping its old values
                if (_context.Entry(student).State == EntityState.Detached)
                {
                    throw new InvalidOperationException("This student was deleted. Reload the page.");
                }
                if (student.MothraId != null) throw new InvalidOperationException("This student has already been promoted.");
                if (!await _context.Visitors.AnyAsync(v => v.GradYear == gradYear && v.MothraId == mothraId, ct))
                {
                    if (student.StartWeekId == null || student.EndWeekId == null)
                    {
                        throw new InvalidOperationException("Set the student's start and end weeks before promoting them.");
                    }
                    await ValidateWeeksAsync(gradYear, student.StartWeekId.Value, student.EndWeekId.Value, ct);
                    _context.Visitors.Add(new Visitor
                    {
                        MothraId = mothraId,
                        GradYear = gradYear,
                        StartWeekId = student.StartWeekId.Value,
                        EndWeekId = student.EndWeekId.Value,
                        AddUser = modifiedByMothraId,
                        AddDate = DateTime.Now,
                    });
                }

                student.MothraId = mothraId;
                var schedule = await _context.StudentSchedules.Where(s => s.ExternalStudentId == id).ToListAsync(ct);
                foreach (var entry in schedule)
                {
                    entry.MothraId = mothraId;
                    entry.ExternalStudentId = null;
                }
                Audit(gradYear, mothraId, modifiedByMothraId,
                    $"Promoted external student {student.FirstName} {student.LastName} ({id}) and moved {schedule.Count} scheduled weeks to their account.");

                // One SaveChanges, so the visitor, the link and the schedule move together
                await _context.SaveOrConflictAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
            return await GetExternalStudentAsync(id, cancellationToken);
        }

        private async Task<(int StartNum, int EndNum)> ValidateWeeksAsync(int gradYear, int startWeekId, int endWeekId, CancellationToken cancellationToken)
        {
            var weekNums = await _context.WeekGradYears.AsNoTracking()
                .Where(wg => wg.GradYear == gradYear && (wg.WeekId == startWeekId || wg.WeekId == endWeekId))
                .ToDictionaryAsync(wg => wg.WeekId, wg => wg.WeekNum, cancellationToken);
            if (!weekNums.TryGetValue(startWeekId, out var startNum) || !weekNums.TryGetValue(endWeekId, out var endNum))
            {
                throw new InvalidOperationException($"Choose start and end weeks from grad year {gradYear}.");
            }
            if (startNum > endNum)
            {
                throw new InvalidOperationException("The end week must not be before the start week.");
            }
            return (startNum, endNum);
        }

        private Task<string?> PersonNameAsync(string mothraId, CancellationToken cancellationToken) =>
            _context.Persons.AsNoTracking().Where(p => p.IdsMothraId == mothraId).Select(p => p.PersonDisplayFullName)
                .FirstOrDefaultAsync(cancellationToken);

        private Task<ExternalStudentDto?> GetExternalStudentAsync(int id, CancellationToken cancellationToken) =>
            ToDtos(_context.ExternalStudents.Where(s => s.ExternalStudentId == id)).FirstOrDefaultAsync(cancellationToken);

        private IQueryable<ExternalStudentDto> ToDtos(IQueryable<ExternalStudent> students) =>
            students.AsNoTracking().Select(s => new ExternalStudentDto
            {
                ExternalStudentId = s.ExternalStudentId,
                FirstName = s.FirstName,
                LastName = s.LastName,
                Email = s.Email,
                GradYear = s.GradYear,
                MothraId = s.MothraId,
                StartWeekId = s.StartWeekId,
                EndWeekId = s.EndWeekId,
                ScheduledWeeks = _context.StudentSchedules.Count(ss => ss.ExternalStudentId == s.ExternalStudentId),
            });

        private void Audit(int gradYear, string mothraId, string modifiedByMothraId, string message) =>
            _auditService.AddAdminAudit(new AdminAudit
            {
                Area = AuditArea,
                GradYear = gradYear,
                MothraId = mothraId,
                Message = message,
                ModifiedBy = modifiedByMothraId,
            });
    }
}
