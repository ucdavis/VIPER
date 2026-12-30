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
    public class ServiceManagementService : IServiceManagementService
    {
        private readonly ClinicalSchedulerContext _context;

        public ServiceManagementService(ClinicalSchedulerContext context)
        {
            _context = context;
        }

        public async Task<List<ManagedServiceSummaryDto>> GetServicesAsync(bool? active = null, CancellationToken cancellationToken = default)
        {
            var dtos = await _context.Services.AsNoTracking()
                .Where(s => active == null || (s.Active == true) == active)
                .OrderBy(s => s.ServiceName)
                .ProjectToManagedServiceSummaryDto()
                .ToListAsync(cancellationToken);
            var chiefs = (await GetChiefsAsync(null, cancellationToken)).ToLookup(c => c.ServiceId, c => c.Chief);
            foreach (var dto in dtos)
            {
                dto.Chiefs = chiefs[dto.ServiceId].ToList();
            }
            await AddModifierNamesAsync(dtos, cancellationToken);
            return dtos;
        }

        public async Task<ManagedServiceDto?> GetServiceAsync(int serviceId, CancellationToken cancellationToken = default)
        {
            var service = await _context.Services.AsNoTracking().FirstOrDefaultAsync(s => s.ServiceId == serviceId, cancellationToken);
            if (service == null) return null;
            var chiefs = await GetChiefsAsync(serviceId, cancellationToken);
            var dto = ToDto(service, chiefs.Select(c => c.Chief));
            await AddModifierNamesAsync([dto], cancellationToken);
            return dto;
        }

        public async Task<ManagedServiceDto> CreateServiceAsync(SaveServiceRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var service = new Service();
            Apply(request, service, modifiedByMothraId);
            _context.Services.Add(service);
            await _context.SaveChangesAsync(cancellationToken);
            return ToDto(service, []);
        }

        public async Task<ManagedServiceDto?> UpdateServiceAsync(int serviceId, SaveServiceRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == serviceId, cancellationToken);
            if (service == null) return null;
            if (request.ApplyStudentLimitsToGradYear is { } limitsYear
                && !await _context.Statuses.AnyAsync(s => s.GradYear == limitsYear, cancellationToken))
            {
                throw new InvalidOperationException($"Grad year {limitsYear} is not set up, so its weekly limits cannot be changed.");
            }

            Apply(request, service, modifiedByMothraId);

            if (request.ApplyStudentLimitsToGradYear is { } gradYear)
            {
                var weekIds = _context.WeekGradYears.Where(wg => wg.GradYear == gradYear).Select(wg => wg.WeekId);
                var prefs = await _context.RotationWeeklyPrefs
                    .Where(p => p.Rotation.ServiceId == serviceId && p.Rotation.Active && weekIds.Contains(p.WeekId))
                    .ToListAsync(cancellationToken);
                var now = DateTime.Now;
                foreach (var pref in prefs)
                {
                    pref.MinStudents = request.MinStudents!.Value;
                    pref.MaxStudents = request.MaxStudents!.Value;
                    pref.ModifiedBy = modifiedByMothraId;
                    pref.ModifiedDate = now;
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            return await GetServiceAsync(serviceId, cancellationToken);
        }

        public async Task<ServiceDeleteResult> DeleteServiceAsync(int serviceId, CancellationToken cancellationToken = default)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == serviceId, cancellationToken);
            if (service == null) return ServiceDeleteResult.NotFound;

            var inUse = await _context.Rotations.AnyAsync(r => r.ServiceId == serviceId, cancellationToken)
                || await _context.ServiceRequests.AnyAsync(r => r.ServiceId == serviceId, cancellationToken);
            if (!inUse)
            {
                _context.ServiceChiefs.RemoveRange(_context.ServiceChiefs.Where(c => c.ServiceId == serviceId));
                _context.Services.Remove(service);
                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                    return ServiceDeleteResult.Deleted;
                }
                catch (DbUpdateException ex) when (ex.IsDataRejection())
                {
                    // Another table still refers to it, such as a core service; nothing was deleted
                    _context.ChangeTracker.Clear();
                    service = await _context.Services.FirstAsync(s => s.ServiceId == serviceId, cancellationToken);
                }
            }

            // Unlike ColdFusion, the chiefs stay, so reactivating the service restores them.
            service.Active = false;
            await _context.SaveChangesAsync(cancellationToken);
            return ServiceDeleteResult.Inactivated;
        }

        public async Task<ManagedServiceDto?> AddChiefAsync(int serviceId, string email, CancellationToken cancellationToken = default)
        {
            if (!await _context.Services.AnyAsync(s => s.ServiceId == serviceId, cancellationToken)) return null;

            var mothraId = await CampusEmail.FindMothraIdAsync(_context, email, cancellationToken)
                ?? throw new InvalidOperationException($"No person was found with the email {email}.");

            // Serializable, so two adds of the same chief cannot both pass the check
            await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                if (await _context.ServiceChiefs.AnyAsync(c => c.ServiceId == serviceId && c.MothraId == mothraId, ct)) return false;
                _context.ServiceChiefs.Add(new ServiceChief { ServiceId = serviceId, MothraId = mothraId });
                await _context.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
            return await GetServiceAsync(serviceId, cancellationToken);
        }

        public async Task<ManagedServiceDto?> RemoveChiefAsync(int serviceId, int chiefId, CancellationToken cancellationToken = default)
        {
            var chief = await _context.ServiceChiefs.FirstOrDefaultAsync(c => c.Id == chiefId && c.ServiceId == serviceId, cancellationToken);
            if (chief == null) return null;
            _context.ServiceChiefs.Remove(chief);
            await _context.SaveChangesAsync(cancellationToken);
            return await GetServiceAsync(serviceId, cancellationToken);
        }

        private static void Apply(SaveServiceRequest request, Service service, string modifiedByMothraId)
        {
            ClinicalSchedulerMapper.ApplyServiceSettings(request, service);
            service.ServiceName = request.ServiceName.Trim();
            service.ShortName = request.ShortName.Trim();
            service.ScheduleEditPermission = string.IsNullOrWhiteSpace(request.ScheduleEditPermission) ? null : request.ScheduleEditPermission.Trim();
            service.ModifiedBy = modifiedByMothraId;
            service.LastModified = DateTime.Now;
        }

        private static ManagedServiceDto ToDto(Service service, IEnumerable<ServiceChiefDto> chiefs)
        {
            var dto = ClinicalSchedulerMapper.ToManagedServiceDto(service);
            dto.Chiefs = chiefs.ToList();
            return dto;
        }

        private async Task AddModifierNamesAsync(IReadOnlyCollection<ManagedServiceSummaryDto> services, CancellationToken cancellationToken)
        {
            var ids = services.Select(s => s.ModifiedBy).OfType<string>().Distinct().ToList();
            var people = await _context.Persons.AsNoTracking()
                .Where(p => EF.Parameter(ids).Contains(p.IdsMothraId))
                .Select(p => new { p.IdsMothraId, p.PersonDisplayFullName })
                .ToListAsync(cancellationToken);
            var names = people.ToLookup(p => p.IdsMothraId, p => p.PersonDisplayFullName);
            foreach (var service in services)
            {
                service.ModifiedByName = service.ModifiedBy == null ? null : names[service.ModifiedBy].FirstOrDefault();
            }
        }

        private async Task<List<(int ServiceId, ServiceChiefDto Chief)>> GetChiefsAsync(int? serviceId, CancellationToken cancellationToken)
        {
            var chiefs = await (
                    from c in _context.ServiceChiefs.AsNoTracking()
                    where serviceId == null || c.ServiceId == serviceId
                    join p in _context.Persons.AsNoTracking() on c.MothraId equals p.IdsMothraId into people
                    from p in people.DefaultIfEmpty()
                    select new { c.Id, c.ServiceId, c.MothraId, FullName = p != null ? p.PersonDisplayFullName : null })
                .ToListAsync(cancellationToken);
            return chiefs
                .OrderBy(c => c.FullName ?? c.MothraId, StringComparer.OrdinalIgnoreCase)
                .Select(c => (c.ServiceId, new ServiceChiefDto { Id = c.Id, MothraId = c.MothraId, FullName = c.FullName ?? c.MothraId }))
                .ToList();
        }
    }
}
