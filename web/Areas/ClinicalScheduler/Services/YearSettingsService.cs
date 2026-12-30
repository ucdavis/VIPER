using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports ColdFusion's manage/inc_yearSettings, processForms.rollover and manage/inc_weeks.
    /// </summary>
    public class YearSettingsService : IYearSettingsService
    {
        /// <summary>Term code ColdFusion stores when no semester term covers a new week</summary>
        public const int UnknownTermCode = 999999;
        private const string SemesterTermType = "S";
        private const string SAStreamCourse = "433A";
        private const string LAStreamCourse = "434A";

        private readonly ClinicalSchedulerContext _context;
        private readonly CoursesContext _coursesContext;

        public YearSettingsService(ClinicalSchedulerContext context, CoursesContext coursesContext)
        {
            _context = context;
            _coursesContext = coursesContext;
        }

        public async Task<List<YearSettingsDto>> GetYearsAsync(CancellationToken cancellationToken = default)
        {
            var years = await _context.Statuses.AsNoTracking()
                .OrderByDescending(s => s.GradYear)
                .ToListAsync(cancellationToken);
            return years.Select(ClinicalSchedulerMapper.ToYearSettingsDto).ToList();
        }

        public async Task<ExpectedYearSettingsDto> GetExpectedAsync(int gradYear, CancellationToken cancellationToken = default)
        {
            // VIPER 1's student selection looks up stream enrollment in this same term
            var termCode = $"{gradYear - 2}09";
            var crns = await _coursesContext.Baseinfos.AsNoTracking()
                .Where(b => b.BaseinfoTermCode == termCode && b.BaseinfoSubjCode == "VET" && b.BaseinfoSeqNumb == "001"
                    && (b.BaseinfoCrseNumb == SAStreamCourse || b.BaseinfoCrseNumb == LAStreamCourse))
                .ToDictionaryAsync(b => b.BaseinfoCrseNumb.Trim(), b => b.BaseinfoCrn.Trim(), cancellationToken);
            var weeks = await _context.WeekGradYears.AsNoTracking().CountAsync(wg => wg.GradYear == gradYear, cancellationToken);
            return new ExpectedYearSettingsDto
            {
                SAStreamCrn = crns.GetValueOrDefault(SAStreamCourse),
                LAStreamCrn = crns.GetValueOrDefault(LAStreamCourse),
                NumWeeks = weeks == 0 ? null : weeks,
            };
        }

        public async Task<YearSettingsDto?> UpdateYearAsync(int gradYear, UpdateYearSettingsRequest request, CancellationToken cancellationToken = default)
        {
            var status = await _context.Statuses.FirstOrDefaultAsync(s => s.GradYear == gradYear, cancellationToken);
            if (status == null) return null;

            // The scheduler needs a default of each kind, so one moves by choosing another year
            var others = _context.Statuses.Where(s => s.GradYear != gradYear);
            if ((status.DefaultGradYear && !request.DefaultGradYear && !await others.AnyAsync(s => s.DefaultGradYear, cancellationToken))
                || (status.DefaultSelectionYear && !request.DefaultSelectionYear && !await others.AnyAsync(s => s.DefaultSelectionYear, cancellationToken)))
            {
                throw new InvalidOperationException("Choose another year as the default instead of clearing it here.");
            }

            // A year kept as the default is saved even if nothing changed, so its concurrency check
            // fails when another save has just moved the default away
            var keepsDefault = (status.DefaultGradYear && request.DefaultGradYear) || (status.DefaultSelectionYear && request.DefaultSelectionYear);
            ClinicalSchedulerMapper.ApplyYearSettings(request, status);
            if (keepsDefault) _context.Entry(status).Property(s => s.DefaultGradYear).IsModified = true;
            status.SAStreamCrn = request.SAStreamCrn?.Trim() ?? string.Empty;
            status.LAStreamCrn = request.LAStreamCrn?.Trim() ?? string.Empty;

            // Only one year can be the default grad year, and one the default selection year.
            if (request.DefaultGradYear || request.DefaultSelectionYear)
            {
                var defaults = await others.Where(s => s.DefaultGradYear || s.DefaultSelectionYear).ToListAsync(cancellationToken);
                foreach (var other in defaults)
                {
                    if (request.DefaultGradYear) other.DefaultGradYear = false;
                    if (request.DefaultSelectionYear) other.DefaultSelectionYear = false;
                }
            }

            await _context.SaveOrConflictAsync(cancellationToken);
            return ClinicalSchedulerMapper.ToYearSettingsDto(status);
        }

        public async Task<RolloverResultDto> RolloverAsync(RolloverRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var newYear = request.NewGradYear;
            var startDate = request.StartDate!.Value.Date;
            var endDate = request.EndDate!.Value.Date;

            // Unlike ColdFusion, only the year after the latest one can be created, so a rerun
            // cannot reset an existing year's flags or duplicate its weeks and didactics.
            var latest = await _context.Statuses.AsNoTracking().OrderByDescending(s => s.GradYear).FirstOrDefaultAsync(cancellationToken)
                ?? throw new InvalidOperationException("No grad year exists to roll over from.");
            if (newYear != latest.GradYear + 1)
            {
                throw new InvalidOperationException($"The next grad year to create is {latest.GradYear + 1}.");
            }

            var rotations = await _context.Rotations
                .Where(r => r.Active && r.Service.Active == true)
                .Select(r => new { r.RotId, r.Service.ServiceName, r.Service.MinStudents, r.Service.MaxStudents })
                .ToListAsync(cancellationToken);
            var missingLimits = rotations.Where(r => r.MinStudents == null || r.MaxStudents == null)
                .Select(r => r.ServiceName).Distinct().Order().ToList();
            if (missingLimits.Count > 0)
            {
                // RotationWeeklyPref.MinStudents/MaxStudents are NOT NULL; ColdFusion fails with a database error here.
                throw new InvalidOperationException(
                    $"Set the minimum and maximum students on these services first: {string.Join(", ", missingLimits)}.");
            }

            var lastWeekEnd = await _context.Weeks.MaxAsync(w => (DateTime?)w.DateEnd, cancellationToken) ?? DateTime.MinValue;
            var existingWeeks = await _context.Weeks
                .Where(w => w.DateStart >= startDate && w.DateStart < endDate.AddDays(1))
                .ToListAsync(cancellationToken);
            var terms = await GetSemesterTermsAsync(startDate, endDate.AddDays(6), cancellationToken);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var result = new RolloverResultDto { GradYear = newYear };

            _context.Statuses.Add(new Status
            {
                GradYear = newYear,
                OpenDate = latest.OpenDate.AddYears(1),
                CloseDate = latest.CloseDate.AddYears(1),
                NumWeeks = latest.NumWeeks,
                ExtRequestOpen = latest.ExtRequestOpen?.AddYears(1),
                ExtRequestDeadline = latest.ExtRequestDeadline?.AddYears(1),
                ExtRequestReopen = latest.ExtRequestReopen?.AddYears(1),
                SAStreamCrn = string.Empty,
                LAStreamCrn = string.Empty,
            });

            var yearWeeks = new List<Week>();
            var weekNum = 1;
            for (var day = startDate; day <= endDate; day = day.AddDays(7), weekNum++)
            {
                Week week;
                if (day > lastWeekEnd)
                {
                    week = new Week
                    {
                        DateStart = day,
                        DateEnd = day.AddDays(6),
                        TermCode = terms.Where(t => t.Start <= day && day <= t.End).Select(t => t.Code).DefaultIfEmpty(UnknownTermCode).Max(),
                        // Two-week blocks start on odd week numbers
                        StartWeek = weekNum % 2 == 1,
                        ExtendedRotation = false,
                        ForcedVacation = false,
                    };
                    _context.Weeks.Add(week);
                    result.WeeksCreated++;
                }
                else
                {
                    week = existingWeeks.FirstOrDefault(w => w.DateStart.Date == day)
                        ?? throw new InvalidOperationException(
                            $"{day:d} is not the start of an existing week. Start on an existing week, or after {lastWeekEnd:d}.");
                    result.WeeksReused++;
                }
                _context.WeekGradYears.Add(new WeekGradYear { Week = week, GradYear = newYear, WeekNum = weekNum });
                yearWeeks.Add(week);
            }
            if (yearWeeks.Count == 0)
            {
                throw new InvalidOperationException("The date range contains no weeks.");
            }
            await _context.SaveChangesAsync(cancellationToken);

            var firstWeekId = yearWeeks[0].WeekId;
            var previousDidactics = await _context.Didactics.AsNoTracking()
                .Where(d => d.GradYear == latest.GradYear)
                .ToListAsync(cancellationToken);
            foreach (var didactic in previousDidactics)
            {
                _context.Didactics.Add(new Didactic
                {
                    Name = didactic.Name,
                    GradYear = newYear,
                    StartWeekId = firstWeekId,
                    EndWeekId = firstWeekId,
                    CourseNum = didactic.CourseNum,
                    NumWeeks = didactic.NumWeeks,
                    DidacticType = didactic.DidacticType,
                    Requires = NullIfBlank(didactic.Requires),
                    RequiresPrimaryEmphasis = NullIfBlank(didactic.RequiresPrimaryEmphasis),
                    ForcesClinicalEmphasisId = didactic.ForcesClinicalEmphasisId,
                    // ColdFusion makes every copy active; an inactive didactic stays inactive here
                    Active = didactic.Active ?? true,
                });
            }
            result.DidacticsCopied = previousDidactics.Count;

            var weekIds = yearWeeks.Select(w => w.WeekId).ToList();
            var existingPrefs = (await _context.RotationWeeklyPrefs
                    .Where(p => EF.Parameter(weekIds).Contains(p.WeekId))
                    .Select(p => new { p.RotId, p.WeekId })
                    .ToListAsync(cancellationToken))
                .Select(p => (p.RotId, p.WeekId))
                .ToHashSet();
            var now = DateTime.Now;
            foreach (var rotation in rotations)
            {
                foreach (var weekId in weekIds.Where(id => !existingPrefs.Contains((rotation.RotId, id))))
                {
                    _context.RotationWeeklyPrefs.Add(new RotationWeeklyPref
                    {
                        RotId = rotation.RotId,
                        WeekId = weekId,
                        MinStudents = rotation.MinStudents!.Value,
                        MaxStudents = rotation.MaxStudents!.Value,
                        ModifiedBy = modifiedByMothraId,
                        ModifiedDate = now,
                        GradeMode = RotationManagementService.DefaultGradeMode,
                        GradeModeLevel = RotationManagementService.RotationLevel,
                    });
                    result.WeeklyPrefsCreated++;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }

        public async Task<List<ManagedWeekDto>> GetWeeksAsync(int gradYear, CancellationToken cancellationToken = default)
        {
            var weeks = await _context.WeekGradYears.AsNoTracking()
                .Where(wg => wg.GradYear == gradYear)
                .OrderBy(wg => wg.WeekNum)
                .Select(wg => new ManagedWeekDto
                {
                    WeekId = wg.WeekId,
                    WeekNum = wg.WeekNum,
                    DateStart = wg.Week.DateStart,
                    DateEnd = wg.Week.DateEnd,
                    TermCode = wg.Week.TermCode,
                    ExtendedRotation = wg.Week.ExtendedRotation,
                    StartWeek = wg.Week.StartWeek == true,
                    ForcedVacation = wg.Week.ForcedVacation == true,
                })
                .ToListAsync(cancellationToken);

            var weekIds = weeks.Select(w => w.WeekId).ToList();
            var shared = (await _context.WeekGradYears.AsNoTracking()
                    .Where(wg => wg.GradYear != gradYear && EF.Parameter(weekIds).Contains(wg.WeekId))
                    .Select(wg => new { wg.WeekId, wg.GradYear })
                    .ToListAsync(cancellationToken))
                .ToLookup(wg => wg.WeekId, wg => wg.GradYear);
            foreach (var week in weeks)
            {
                week.SharedWithGradYears = shared[week.WeekId].Order().ToList();
            }
            return weeks;
        }

        public async Task<ManagedWeekDto?> UpdateWeekAsync(int gradYear, int weekId, UpdateWeekRequest request, CancellationToken cancellationToken = default)
        {
            var inYear = await _context.WeekGradYears.AnyAsync(wg => wg.GradYear == gradYear && wg.WeekId == weekId, cancellationToken);
            var week = inYear ? await _context.Weeks.FirstOrDefaultAsync(w => w.WeekId == weekId, cancellationToken) : null;
            if (week == null) return null;
            // VIPER 1 builds week blocks from the start weeks and fails when week 1 is not one
            if (week.StartWeek == true && !request.StartWeek
                && await _context.WeekGradYears.AnyAsync(wg => wg.WeekId == weekId && wg.WeekNum == 1, cancellationToken))
            {
                throw new InvalidOperationException("Week 1 of a grad year must be a start week.");
            }

            week.DateStart = request.DateStart!.Value.Date;
            week.DateEnd = request.DateEnd!.Value.Date;
            week.TermCode = request.TermCode;
            week.ExtendedRotation = request.ExtendedRotation;
            week.StartWeek = request.StartWeek;
            await _context.SaveChangesAsync(cancellationToken);

            return (await GetWeeksAsync(gradYear, cancellationToken)).First(w => w.WeekId == weekId);
        }

        private async Task<List<(int Code, DateTime Start, DateTime End)>> GetSemesterTermsAsync(DateTime from, DateTime to, CancellationToken cancellationToken)
        {
            var terms = await _coursesContext.Terminfos.AsNoTracking()
                .Where(t => t.TermCollCode == "VM" && t.TermTermType == SemesterTermType && t.TermStartDate <= to && t.TermEndDate >= from)
                .Select(t => new { t.TermCode, t.TermStartDate, t.TermEndDate })
                .ToListAsync(cancellationToken);
            return terms
                .Where(t => int.TryParse(t.TermCode, out _))
                .Select(t => (int.Parse(t.TermCode), t.TermStartDate.Date, t.TermEndDate.Date))
                .ToList();
        }

        private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
