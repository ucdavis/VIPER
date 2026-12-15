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
    public class CoreServiceManagementService : ICoreServiceManagementService
    {
        private readonly ClinicalSchedulerContext _context;

        public CoreServiceManagementService(ClinicalSchedulerContext context)
        {
            _context = context;
        }

        public async Task<List<ClinicalEmphasisDto>> GetEmphasesAsync(CancellationToken cancellationToken = default)
        {
            var linked = _context.PrimaryEmphasisLinks.Select(l => l.ClinicalEmphasisId);
            return await _context.ClinicalEmphases.AsNoTracking()
                .Where(e => linked.Contains(e.ClinicalEmphasisId))
                .OrderBy(e => e.ClinicalEmphasisId)
                .Select(e => new ClinicalEmphasisDto { ClinicalEmphasisId = e.ClinicalEmphasisId, Name = e.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<CoreServiceDto>> GetCoreServicesAsync(int emphasisId, CancellationToken cancellationToken = default)
        {
            var usedCoreIds = _context.StudentCoreServices.Select(s => s.CoreId);
            var cores = await _context.CoreServices.AsNoTracking()
                .Where(c => c.EmphasisId == emphasisId)
                .OrderBy(c => c.CoreOrder).ThenBy(c => c.CoreId)
                .Select(c => new CoreServiceDto
                {
                    CoreId = c.CoreId,
                    CoreName = c.CoreName,
                    EmphasisId = emphasisId,
                    NumWeeks = c.NumWeeks,
                    MinWeeks = c.MinWeeks,
                    MaxWeeks = c.MaxWeeks,
                    CoreOrder = c.CoreOrder,
                    InUse = usedCoreIds.Contains(c.CoreId),
                    // ColdFusion shows only links made under the core's emphasis
                    Services = c.ServiceLinks
                        .Where(l => l.EmphasisId == emphasisId)
                        .OrderBy(l => l.Service.ServiceName)
                        .Select(l => new CoreServiceLinkDto { ServiceId = l.ServiceId, ServiceName = l.Service.ServiceName })
                        .ToList(),
                })
                .ToListAsync(cancellationToken);
            return cores;
        }

        public async Task<CoreServiceDto> CreateCoreServiceAsync(SaveCoreServiceRequest request, CancellationToken cancellationToken = default)
        {
            await ValidateAsync(request, cancellationToken);
            var core = new CoreService();
            _context.CoreServices.Add(core);
            Apply(request, core);
            await _context.SaveChangesAsync(cancellationToken);
            return await GetAsync(core.CoreId, request.EmphasisId, cancellationToken);
        }

        public async Task<CoreServiceDto?> UpdateCoreServiceAsync(int coreId, SaveCoreServiceRequest request, CancellationToken cancellationToken = default)
        {
            var core = await _context.CoreServices.Include(c => c.ServiceLinks)
                .FirstOrDefaultAsync(c => c.CoreId == coreId, cancellationToken);
            if (core == null) return null;
            await ValidateAsync(request, cancellationToken);
            Apply(request, core);
            await _context.SaveChangesAsync(cancellationToken);
            return await GetAsync(coreId, request.EmphasisId, cancellationToken);
        }

        public async Task<bool> DeleteCoreServiceAsync(int coreId, CancellationToken cancellationToken = default)
        {
            // Serializable, so a student cannot choose the core between the check and the delete
            return await TransactionHelper.ExecuteInTransactionAsync(_context.Database, async ct =>
            {
                var core = await _context.CoreServices.Include(c => c.ServiceLinks)
                    .FirstOrDefaultAsync(c => c.CoreId == coreId, ct);
                if (core == null) return false;
                if (await _context.StudentCoreServices.AnyAsync(s => s.CoreId == coreId, ct))
                {
                    throw new InvalidOperationException($"Students have chosen services for {core.CoreName}, so it cannot be deleted.");
                }
                // One SaveChanges, so the links are not lost if the core cannot be deleted
                _context.ServiceCoreServices.RemoveRange(core.ServiceLinks);
                _context.CoreServices.Remove(core);
                await _context.SaveChangesAsync(ct);
                return true;
            }, IsolationLevel.Serializable, cancellationToken);
        }

        private async Task ValidateAsync(SaveCoreServiceRequest request, CancellationToken cancellationToken)
        {
            if (!await _context.ClinicalEmphases.AnyAsync(e => e.ClinicalEmphasisId == request.EmphasisId, cancellationToken))
            {
                throw new InvalidOperationException("The clinical emphasis does not exist.");
            }
            var serviceIds = request.ServiceIds.Distinct().ToList();
            var found = await _context.Services.CountAsync(s => EF.Parameter(serviceIds).Contains(s.ServiceId), cancellationToken);
            if (found != serviceIds.Count)
            {
                throw new InvalidOperationException("A chosen service does not exist.");
            }
        }

        /// <summary>Sets the core's fields and makes its links match the requested services, as ColdFusion does</summary>
        private static void Apply(SaveCoreServiceRequest request, CoreService core)
        {
            ClinicalSchedulerMapper.ApplyCoreService(request, core);
            core.CoreName = request.CoreName.Trim();

            var wanted = request.ServiceIds.ToHashSet();
            foreach (var link in core.ServiceLinks.Where(l => !wanted.Contains(l.ServiceId)).ToList())
            {
                core.ServiceLinks.Remove(link);
            }
            foreach (var link in core.ServiceLinks) link.EmphasisId = request.EmphasisId;
            var linked = core.ServiceLinks.Select(l => l.ServiceId).ToHashSet();
            foreach (var serviceId in wanted.Where(id => !linked.Contains(id)))
            {
                core.ServiceLinks.Add(new ServiceCoreService { ServiceId = serviceId, EmphasisId = request.EmphasisId });
            }
        }

        private async Task<CoreServiceDto> GetAsync(int coreId, int emphasisId, CancellationToken cancellationToken) =>
            (await GetCoreServicesAsync(emphasisId, cancellationToken)).First(c => c.CoreId == coreId);
    }
}
