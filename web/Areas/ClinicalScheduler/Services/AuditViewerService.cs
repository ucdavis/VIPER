using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Queries for the request, admin and externship request audit logs. Names come from left joins
    /// to Persons so a row whose person no longer resolves still shows, with its MothraID.
    /// </summary>
    public partial class AuditViewerService : IAuditViewerService
    {
        /// <summary>Row cap per query, as in the ColdFusion request and schedule audit pages</summary>
        public const int MaxRows = 2500;

        private readonly ClinicalSchedulerContext _context;

        public AuditViewerService(ClinicalSchedulerContext context)
        {
            _context = context;
        }

        public async Task<List<RequestAuditEntryDto>> GetRequestAuditAsync(RequestAuditFilter filter, CancellationToken cancellationToken = default)
        {
            var audits = _context.RequestAudits.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filter.Section)) audits = audits.Where(a => a.Section == filter.Section);
            if (!string.IsNullOrWhiteSpace(filter.Student)) audits = audits.Where(a => a.StudentMothraId == filter.Student);
            if (!string.IsNullOrWhiteSpace(filter.ModifiedBy)) audits = audits.Where(a => a.ModifiedBy == filter.ModifiedBy);
            if (!string.IsNullOrWhiteSpace(filter.Search)) audits = audits.Where(a => a.Detail.Contains(filter.Search));
            if (filter.From is { } from) audits = audits.Where(a => a.ModifiedTime >= from.Date);
            if (filter.To is { } to && to.Date < DateTime.MaxValue.Date) audits = audits.Where(a => a.ModifiedTime < to.Date.AddDays(1));

            var rows = await (
                from a in audits
                join sp in _context.Persons on a.StudentMothraId equals sp.IdsMothraId into studentJoin
                from sp in studentJoin.DefaultIfEmpty()
                join mp in _context.Persons on a.ModifiedBy equals mp.IdsMothraId into modifierJoin
                from mp in modifierJoin.DefaultIfEmpty()
                orderby a.ModifiedTime descending
                select new RequestAuditEntryDto
                {
                    Id = a.RequestAuditId,
                    Section = a.Section,
                    Action = a.Action,
                    Detail = a.Detail,
                    StudentMothraId = a.StudentMothraId,
                    StudentName = sp != null ? sp.PersonDisplayFullName : a.StudentMothraId,
                    ModifiedBy = a.ModifiedBy,
                    ModifiedByName = mp != null ? mp.PersonDisplayFullName : a.ModifiedBy,
                    TimeStamp = a.ModifiedTime,
                })
                .Take(MaxRows)
                .ToListAsync(cancellationToken);
            await NameDetailIdsAsync(rows, cancellationToken);
            return rows;
        }

        /// <summary>
        /// Some request details store didactic and emphasis ids. Shows their names, as the ColdFusion
        /// request audit did; an id that no longer resolves stays as it is.
        /// </summary>
        private async Task NameDetailIdsAsync(List<RequestAuditEntryDto> rows, CancellationToken cancellationToken)
        {
            var didacticRows = rows.Where(r => r.Section == "Didactic").ToList();
            if (didacticRows.Count > 0)
            {
                var didactics = await _context.Didactics.AsNoTracking()
                    .ToDictionaryAsync(d => d.DidacticId, d => d.Name, cancellationToken);
                var primary = await _context.PrimaryEmphases.AsNoTracking()
                    .Where(p => p.Abbreviation != null)
                    .ToDictionaryAsync(p => p.PrimaryEmphasisId, p => p.Abbreviation!, cancellationToken);
                foreach (var row in didacticRows)
                {
                    row.Detail = NameIds(DidacticIds(), row.Detail, didactics);
                    row.Detail = NameIds(PrimaryEmphasisId(), row.Detail, primary);
                }
            }

            var clinicalRows = rows.Where(r => r.Section == "ClinicalEmphasis").ToList();
            if (clinicalRows.Count > 0)
            {
                var clinical = await _context.ClinicalEmphases.AsNoTracking()
                    .ToDictionaryAsync(c => c.ClinicalEmphasisId, c => c.Name, cancellationToken);
                foreach (var row in clinicalRows)
                {
                    row.Detail = NameIds(ClinicalEmphasisId(), row.Detail, clinical);
                }
            }
        }

        private static string NameIds(Regex ids, string detail, Dictionary<int, string> names) =>
            ids.Replace(detail, match => string.Join(", ", match.Value.Split(',')
                .Select(id => int.TryParse(id, out var key) && names.TryGetValue(key, out var name) ? name : id)));

        // "Set didactic B: 103,105 SE: 109"
        [GeneratedRegex(@"(?<=^Set didactic B: )\d+(,\d+)*|(?<=^Set didactic B: .* SE: )\d+", RegexOptions.None, 1000)]
        private static partial Regex DidacticIds();

        [GeneratedRegex(@"(?<=^Set Primary Emphasis: )\d+", RegexOptions.None, 1000)]
        private static partial Regex PrimaryEmphasisId();

        [GeneratedRegex(@"(?<=^Set Clinical Emphasis: )\d+", RegexOptions.None, 1000)]
        private static partial Regex ClinicalEmphasisId();

        public Task<List<string>> GetRequestAuditSectionsAsync(CancellationToken cancellationToken = default) =>
            _context.RequestAudits.AsNoTracking()
                .Select(a => a.Section).Distinct().OrderBy(s => s)
                .ToListAsync(cancellationToken);

        public Task<List<AuditModifierDto>> GetRequestAuditPeopleAsync(bool modifiers, CancellationToken cancellationToken = default)
        {
            var ids = modifiers
                ? _context.RequestAudits.AsNoTracking().Select(a => a.ModifiedBy)
                : _context.RequestAudits.AsNoTracking().Select(a => a.StudentMothraId);
            return ResolvePeopleAsync(ids, cancellationToken);
        }

        public async Task<List<AdminAuditEntryDto>> GetAdminAuditAsync(AdminAuditFilter filter, CancellationToken cancellationToken = default)
        {
            var audits = _context.AdminAudits.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(filter.Area)) audits = audits.Where(a => a.Area == filter.Area);
            if (filter.RotationId is { } rotationId) audits = audits.Where(a => a.RotationId == rotationId);
            if (!string.IsNullOrWhiteSpace(filter.ModifiedBy)) audits = audits.Where(a => a.ModifiedBy == filter.ModifiedBy);
            if (filter.From is { } from) audits = audits.Where(a => a.TimeStamp >= from.Date);
            if (filter.To is { } to && to.Date < DateTime.MaxValue.Date) audits = audits.Where(a => a.TimeStamp < to.Date.AddDays(1));

            return await (
                from a in audits
                join r in _context.Rotations on a.RotationId equals r.RotId into rotationJoin
                from r in rotationJoin.DefaultIfEmpty()
                join w in _context.Weeks on a.WeekId equals w.WeekId into weekJoin
                from w in weekJoin.DefaultIfEmpty()
                join mp in _context.Persons on a.ModifiedBy equals mp.IdsMothraId into modifierJoin
                from mp in modifierJoin.DefaultIfEmpty()
                orderby a.TimeStamp descending
                select new AdminAuditEntryDto
                {
                    Id = a.AdminAuditId,
                    Area = a.Area ?? string.Empty,
                    Message = a.Message ?? string.Empty,
                    Detail = a.Detail,
                    GradYear = a.GradYear,
                    RotationId = a.RotationId,
                    RotationName = r != null ? r.Name : null,
                    WeekStart = w != null ? w.DateStart : null,
                    ModifiedBy = a.ModifiedBy,
                    ModifiedByName = mp != null ? mp.PersonDisplayFullName : a.ModifiedBy,
                    TimeStamp = a.TimeStamp,
                })
                .Take(MaxRows)
                .ToListAsync(cancellationToken);
        }

        public Task<List<string>> GetAdminAuditAreasAsync(CancellationToken cancellationToken = default) =>
            _context.AdminAudits.AsNoTracking()
                .Where(a => a.Area != null && a.Area != "")
                .Select(a => a.Area!).Distinct().OrderBy(a => a)
                .ToListAsync(cancellationToken);

        public Task<List<AuditModifierDto>> GetAdminAuditModifiersAsync(CancellationToken cancellationToken = default) =>
            ResolvePeopleAsync(_context.AdminAudits.AsNoTracking().Select(a => a.ModifiedBy), cancellationToken);

        public Task<List<AuditRotationDto>> GetAdminAuditRotationsAsync(CancellationToken cancellationToken = default) =>
            _context.AdminAudits.AsNoTracking()
                .Where(a => a.RotationId != null)
                .Select(a => a.RotationId!.Value).Distinct()
                .Join(_context.Rotations, id => id, r => r.RotId, (id, r) => new AuditRotationDto { RotationId = id, Name = r.Name })
                .OrderBy(r => r.Name)
                .ToListAsync(cancellationToken);

        public async Task<List<ExternalRequestAuditEntryDto>> GetExternalRequestAuditAsync(ExternalRequestAuditFilter filter, CancellationToken cancellationToken = default)
        {
            var audits = _context.ExternalRequestAudits.AsNoTracking();
            if (filter.GradYear is { } gradYear) audits = audits.Where(a => a.GradYear == gradYear);
            if (!string.IsNullOrWhiteSpace(filter.Area)) audits = audits.Where(a => a.Area == filter.Area);
            if (!string.IsNullOrWhiteSpace(filter.Action)) audits = audits.Where(a => a.Action == filter.Action);
            if (!string.IsNullOrWhiteSpace(filter.Student)) audits = audits.Where(a => a.StudentMothraId == filter.Student);
            if (filter.From is { } from) audits = audits.Where(a => a.TimeStamp >= from.Date);
            if (filter.To is { } to && to.Date < DateTime.MaxValue.Date) audits = audits.Where(a => a.TimeStamp < to.Date.AddDays(1));

            return await (
                from a in audits
                join sp in _context.Persons on a.StudentMothraId equals sp.IdsMothraId into studentJoin
                from sp in studentJoin.DefaultIfEmpty()
                join mp in _context.Persons on a.ModifiedBy equals mp.IdsMothraId into modifierJoin
                from mp in modifierJoin.DefaultIfEmpty()
                orderby a.TimeStamp descending
                select new ExternalRequestAuditEntryDto
                {
                    Id = a.ExternalRequestAuditId,
                    GradYear = a.GradYear,
                    Area = a.Area,
                    Action = a.Action,
                    Detail = a.Detail,
                    ExternalRequestId = a.ExternalRequestId,
                    ExternshipId = a.ExternshipId,
                    StudentMothraId = a.StudentMothraId,
                    StudentName = sp != null ? sp.PersonDisplayFullName : (a.StudentMothraId ?? string.Empty),
                    ModifiedBy = a.ModifiedBy,
                    ModifiedByName = mp != null ? mp.PersonDisplayFullName : a.ModifiedBy,
                    TimeStamp = a.TimeStamp,
                })
                .Take(MaxRows)
                .ToListAsync(cancellationToken);
        }

        public Task<List<AuditAreaActionDto>> GetExternalRequestAuditActionsAsync(CancellationToken cancellationToken = default) =>
            _context.ExternalRequestAudits.AsNoTracking()
                .Select(a => new AuditAreaActionDto { Area = a.Area, Action = a.Action })
                .Distinct()
                .OrderBy(a => a.Area).ThenBy(a => a.Action)
                .ToListAsync(cancellationToken);

        public Task<List<AuditModifierDto>> GetExternalRequestAuditStudentsAsync(int? gradYear, CancellationToken cancellationToken = default)
        {
            var audits = _context.ExternalRequestAudits.AsNoTracking().Where(a => a.StudentMothraId != null);
            if (gradYear is { } year) audits = audits.Where(a => a.GradYear == year);
            return ResolvePeopleAsync(audits.Select(a => a.StudentMothraId!), cancellationToken);
        }

        private Task<List<AuditModifierDto>> ResolvePeopleAsync(IQueryable<string> mothraIds, CancellationToken cancellationToken) =>
            (from id in mothraIds.Where(id => id != "").Distinct()
             join p in _context.Persons on id equals p.IdsMothraId into personJoin
             from p in personJoin.DefaultIfEmpty()
             select new AuditModifierDto { MothraId = id, DisplayName = p != null ? p.PersonDisplayFullName : id })
            .AsNoTracking()
            .OrderBy(p => p.DisplayName)
            .ToListAsync(cancellationToken);
    }
}
