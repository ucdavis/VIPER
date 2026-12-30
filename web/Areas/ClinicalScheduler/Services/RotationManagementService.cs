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
    public class RotationManagementService : IRotationManagementService
    {
        public const string RotationLevel = "rotation";
        public const string WeekLevel = "week";
        private const string GradeModeArea = "gradeMode";
        public const string DefaultGradeMode = "letter";

        private static readonly Dictionary<string, string> GradeModeNames = new()
        {
            ["letter"] = "Letter Only",
            ["pnp"] = "Pass/No Pass Only",
            ["any"] = "Letter or Pass/No Pass",
        };

        private readonly ClinicalSchedulerContext _context;
        private readonly IScheduleAuditService _auditService;
        private readonly CoursesContext _coursesContext;

        public RotationManagementService(ClinicalSchedulerContext context, CoursesContext coursesContext, IScheduleAuditService auditService)
        {
            _context = context;
            _coursesContext = coursesContext;
            _auditService = auditService;
        }

        public async Task<List<ManagedRotationDto>> GetRotationsAsync(CancellationToken cancellationToken = default)
        {
            var rotations = await _context.Rotations.AsNoTracking().Include(r => r.Service)
                .OrderBy(r => r.Name).ThenByDescending(r => r.RotId)
                .ToListAsync(cancellationToken);
            return rotations.Select(ClinicalSchedulerMapper.ToManagedRotationDto).ToList();
        }

        public async Task<List<RotationCourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default)
        {
            // Weeks of current and future grad years cover about the last two years of Banner terms
            var minGradYear = DateTime.Today.Year;
            var terms = (await _context.WeekGradYears.AsNoTracking()
                    .Where(wg => wg.GradYear >= minGradYear)
                    .Select(wg => wg.Week.TermCode)
                    .Distinct()
                    .ToListAsync(cancellationToken))
                .Select(t => t.ToString())
                .ToList();
            var courses = await _coursesContext.Baseinfos.AsNoTracking()
                .Where(b => EF.Parameter(terms).Contains(b.BaseinfoTermCode) && (b.BaseinfoSubjCode == "DVM" || b.BaseinfoSubjCode == "VET"))
                .Select(b => new { b.BaseinfoSubjCode, b.BaseinfoCrseNumb, b.BaseinfoTitle, b.BaseinfoTermCode })
                .ToListAsync(cancellationToken);
            // One row per course, titled as its latest term has it
            return courses
                .GroupBy(c => (Subject: c.BaseinfoSubjCode.Trim(), Number: c.BaseinfoCrseNumb.Trim()))
                .Select(g => new RotationCourseDto
                {
                    SubjectCode = g.Key.Subject,
                    CourseNumber = g.Key.Number,
                    Title = g.OrderByDescending(c => c.BaseinfoTermCode, StringComparer.Ordinal).First().BaseinfoTitle.Trim(),
                })
                .ToList();
        }

        public async Task<List<RotationGradeModesDto>> GetGradeModesAsync(int gradYear, CancellationToken cancellationToken = default)
        {
            var weekIds = _context.WeekGradYears.Where(wg => wg.GradYear == gradYear).Select(wg => wg.WeekId);
            var weeks = await _context.RotationWeeklyPrefs.AsNoTracking()
                .Where(p => weekIds.Contains(p.WeekId))
                .Select(p => new { p.RotId, p.GradeMode, p.GradeModeLevel })
                .Distinct()
                .ToListAsync(cancellationToken);
            return weeks.GroupBy(w => w.RotId).Select(g =>
            {
                var modes = RotationGradeModes(g.Select(w => (w.GradeMode, w.GradeModeLevel)).ToList());
                return new RotationGradeModesDto
                {
                    RotId = g.Key,
                    GradeModes = modes,
                    HasOtherWeekModes = modes.Count > 0 && g.Any(w => !string.IsNullOrEmpty(w.GradeMode) && !modes.Contains(w.GradeMode)),
                };
            }).ToList();
        }

        public async Task<ManagedRotationDto> CreateRotationAsync(SaveRotationRequest request, CancellationToken cancellationToken = default)
        {
            await EnsureServiceAllowedAsync(request.ServiceId, null, cancellationToken);
            var rotation = new Rotation();
            Apply(request, rotation);
            _context.Rotations.Add(rotation);
            await _context.SaveChangesAsync(cancellationToken);
            return await GetRotationAsync(rotation.RotId, cancellationToken);
        }

        public async Task<ManagedRotationDto?> UpdateRotationAsync(int rotId, SaveRotationRequest request, CancellationToken cancellationToken = default)
        {
            var rotation = await _context.Rotations.FirstOrDefaultAsync(r => r.RotId == rotId, cancellationToken);
            if (rotation == null) return null;
            await EnsureServiceAllowedAsync(request.ServiceId, rotation.ServiceId, cancellationToken);
            Apply(request, rotation);
            await _context.SaveChangesAsync(cancellationToken);
            return await GetRotationAsync(rotId, cancellationToken);
        }

        public async Task<RotationWeeklyPrefsDto?> GetWeeklyPrefsAsync(int rotId, int gradYear, CancellationToken cancellationToken = default)
        {
            var limits = await _context.Rotations.AsNoTracking()
                .Where(r => r.RotId == rotId)
                .Select(r => new ServiceLimitsDto
                {
                    MinStudents = r.Service.MinStudents,
                    MaxStudents = r.Service.MaxStudents,
                    HardMin = r.Service.HardMin,
                    HardMax = r.Service.HardMax,
                })
                .FirstOrDefaultAsync(cancellationToken);
            if (limits == null) return null;

            var weeks = await (
                    from p in _context.RotationWeeklyPrefs.AsNoTracking()
                    join w in _context.VWeeks.AsNoTracking() on p.WeekId equals w.WeekId
                    where p.RotId == rotId && w.GradYear == gradYear
                    orderby w.WeekNum
                    select new WeeklyPrefDto
                    {
                        RotationWeeklyPrefId = p.RotationWeeklyPrefsId,
                        WeekId = w.WeekId,
                        WeekNum = w.WeekNum,
                        DateStart = w.DateStart,
                        DateEnd = w.DateEnd,
                        StartWeek = w.StartWeek == true,
                        MinStudents = p.MinStudents,
                        MaxStudents = p.MaxStudents,
                        Closed = p.Closed,
                        Virtual = p.Virtual,
                        GradeMode = p.GradeMode,
                        GradeModeLevel = p.GradeModeLevel,
                    })
                .ToListAsync(cancellationToken);

            var modes = RotationGradeModes(weeks.Select(w => (w.GradeMode, w.GradeModeLevel)).ToList());
            return new RotationWeeklyPrefsDto { RotId = rotId, GradYear = gradYear, GradeMode = modes.Count == 1 ? modes[0] : null, ServiceLimits = limits, Weeks = weeks };
        }

        public async Task<RotationWeeklyPrefsDto?> UpdateWeeklyPrefsAsync(int rotId, int gradYear, UpdateWeeklyPrefsRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var prefs = await PrefsOfYear(rotId, gradYear).ToDictionaryAsync(p => p.RotationWeeklyPrefsId, cancellationToken);
            var now = DateTime.Now;
            foreach (var update in request.Weeks)
            {
                if (!prefs.TryGetValue(update.RotationWeeklyPrefId, out var pref))
                {
                    throw new InvalidOperationException("A week does not belong to this rotation and grad year.");
                }
                pref.MinStudents = update.MinStudents;
                pref.MaxStudents = update.MaxStudents;
                pref.Closed = update.Closed;
                pref.Virtual = update.Virtual;
                pref.ModifiedBy = modifiedByMothraId;
                pref.ModifiedDate = now;
            }
            await _context.SaveChangesAsync(cancellationToken);
            return await GetWeeklyPrefsAsync(rotId, gradYear, cancellationToken);
        }

        public async Task<RotationWeeklyPrefsDto?> SetRotationGradeModeAsync(int rotId, int gradYear, string gradeMode, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var rotationName = await RotationNameAsync(rotId, cancellationToken);
            if (rotationName == null) return null;

            // Serializable, so a block reset running at the same time cannot read the old mode and mix them
            await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                var prefs = await PrefsOfYear(rotId, gradYear).Where(p => p.GradeModeLevel != WeekLevel).ToListAsync(ct);
                if (prefs.Count == 0)
                {
                    throw new InvalidOperationException($"No week of {gradYear} uses this rotation's grade mode, so there is nothing to change.");
                }
                foreach (var pref in prefs)
                {
                    pref.GradeMode = gradeMode;
                    pref.GradeModeLevel = RotationLevel;
                }
                AddGradeModeAudit(rotId, gradYear, modifiedByMothraId,
                    $"Rotation Grade mode set to {GradeModeNames[gradeMode]} for {rotationName} year {gradYear}.");
                await _context.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
            return await GetWeeklyPrefsAsync(rotId, gradYear, cancellationToken);
        }

        public async Task<RotationWeeklyPrefsDto?> SetBlockGradeModeAsync(int rotId, int gradYear, int startWeekId, string? gradeMode, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var rotationName = await RotationNameAsync(rotId, cancellationToken);
            if (rotationName == null) return null;

            var weeks = await _context.VWeeks.AsNoTracking()
                .Where(w => w.GradYear == gradYear)
                .OrderBy(w => w.WeekNum)
                .Select(w => new { w.WeekId, w.WeekNum, StartWeek = w.StartWeek == true })
                .ToListAsync(cancellationToken);
            var start = weeks.FindIndex(w => w.WeekId == startWeekId);
            if (start < 0 || !weeks[start].StartWeek)
            {
                throw new InvalidOperationException("Grade mode can only be set from the first week of a block.");
            }
            // A block runs until the week before the next start week
            var block = weeks.Skip(start).TakeWhile((w, i) => i == 0 || !w.StartWeek).ToList();
            var blockWeekIds = block.Select(w => w.WeekId).ToList();

            // Serializable, so the rotation mode read here cannot change before the block is saved
            await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                var current = await GetWeeklyPrefsAsync(rotId, gradYear, ct);
                var prefs = await PrefsOfYear(rotId, gradYear).Where(p => EF.Parameter(blockWeekIds).Contains(p.WeekId)).ToListAsync(ct);
                if (prefs.Count == 0)
                {
                    throw new InvalidOperationException($"This rotation has no weekly preferences for these weeks of {gradYear}.");
                }
                foreach (var pref in prefs)
                {
                    pref.GradeMode = gradeMode ?? current?.GradeMode ?? DefaultGradeMode;
                    pref.GradeModeLevel = gradeMode == null ? RotationLevel : WeekLevel;
                }

                var modeName = gradeMode == null ? "Use rotation setting" : GradeModeNames[gradeMode];
                AddGradeModeAudit(rotId, gradYear, modifiedByMothraId,
                    $"Weekly Grade mode set to {modeName} for rotation {rotationName} year {gradYear} weeks {block[0].WeekNum} - {block[^1].WeekNum}.");
                await _context.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
            return await GetWeeklyPrefsAsync(rotId, gradYear, cancellationToken);
        }

        /// <summary>
        /// As ColdFusion works it out: the modes of the rotation-level weeks, or, with none at rotation level,
        /// the mode every week shares. More than one means the rotation needs its mode set again.
        /// </summary>
        private static List<string> RotationGradeModes(List<(string? Mode, string? Level)> weeks)
        {
            var rotationModes = ModesOf(weeks.Where(w => w.Level == RotationLevel));
            if (rotationModes.Count > 0) return rotationModes;
            var allModes = ModesOf(weeks);
            return allModes.Count == 1 ? allModes : [];
        }

        private static List<string> ModesOf(IEnumerable<(string? Mode, string? Level)> weeks) =>
            weeks.Select(w => w.Mode).OfType<string>().Where(m => m.Length > 0).Distinct().ToList();

        private void AddGradeModeAudit(int rotId, int gradYear, string modifiedByMothraId, string message) =>
            _auditService.AddAdminAudit(new AdminAudit
            {
                Area = GradeModeArea,
                RotationId = rotId,
                GradYear = gradYear,
                Message = message,
                ModifiedBy = modifiedByMothraId,
            });

        private IQueryable<RotationWeeklyPref> PrefsOfYear(int rotId, int gradYear)
        {
            var weekIds = _context.WeekGradYears.Where(wg => wg.GradYear == gradYear).Select(wg => wg.WeekId);
            return _context.RotationWeeklyPrefs.Where(p => p.RotId == rotId && weekIds.Contains(p.WeekId));
        }

        private Task<string?> RotationNameAsync(int rotId, CancellationToken cancellationToken) =>
            _context.Rotations.Where(r => r.RotId == rotId).Select(r => r.Name).FirstOrDefaultAsync(cancellationToken);

        private async Task<ManagedRotationDto> GetRotationAsync(int rotId, CancellationToken cancellationToken) =>
            ClinicalSchedulerMapper.ToManagedRotationDto(
                await _context.Rotations.AsNoTracking().Include(r => r.Service).FirstAsync(r => r.RotId == rotId, cancellationToken));

        /// <summary>New and moved rotations need an active service; a rotation may keep its inactive one.</summary>
        private async Task EnsureServiceAllowedAsync(int serviceId, int? currentServiceId, CancellationToken cancellationToken)
        {
            var active = await _context.Services.Where(s => s.ServiceId == serviceId).Select(s => (bool?)(s.Active == true))
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new InvalidOperationException("The service does not exist.");
            if (!active && serviceId != currentServiceId)
            {
                throw new InvalidOperationException("Choose an active service.");
            }
        }

        private static void Apply(SaveRotationRequest request, Rotation rotation)
        {
            ClinicalSchedulerMapper.ApplyRotationSettings(request, rotation);
            rotation.Name = request.Name.Trim();
            rotation.Abbreviation = request.Abbreviation.Trim();
            rotation.SubjectCode = request.SubjectCode?.Trim() ?? string.Empty;
            rotation.CourseNumber = request.CourseNumber?.Trim() ?? string.Empty;
        }
    }
}
