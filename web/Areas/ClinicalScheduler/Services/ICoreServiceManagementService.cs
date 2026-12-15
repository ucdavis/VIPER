using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports ColdFusion's manage core services page. Core services are per clinical emphasis, not per grad year.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface ICoreServiceManagementService
    {
        /// <summary>Clinical emphases that a primary emphasis leads to</summary>
        Task<List<ClinicalEmphasisDto>> GetEmphasesAsync(CancellationToken cancellationToken = default);
        Task<List<CoreServiceDto>> GetCoreServicesAsync(int emphasisId, CancellationToken cancellationToken = default);
        Task<CoreServiceDto> CreateCoreServiceAsync(SaveCoreServiceRequest request, CancellationToken cancellationToken = default);
        Task<CoreServiceDto?> UpdateCoreServiceAsync(int coreId, SaveCoreServiceRequest request, CancellationToken cancellationToken = default);
        /// <summary>Returns false when the core service does not exist</summary>
        Task<bool> DeleteCoreServiceAsync(int coreId, CancellationToken cancellationToken = default);
    }
}
