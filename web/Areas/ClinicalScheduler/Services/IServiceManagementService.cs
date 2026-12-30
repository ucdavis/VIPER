using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public enum ServiceDeleteResult
    {
        NotFound,
        Deleted,
        /// <summary>The service has rotations or student requests, so it was made inactive instead</summary>
        Inactivated,
    }

    /// <summary>
    /// Ports ColdFusion's manage services and service pages.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IServiceManagementService
    {
        /// <summary>All services, or only the active or inactive ones, without their descriptions and equipment</summary>
        Task<List<ManagedServiceSummaryDto>> GetServicesAsync(bool? active = null, CancellationToken cancellationToken = default);
        Task<ManagedServiceDto?> GetServiceAsync(int serviceId, CancellationToken cancellationToken = default);
        Task<ManagedServiceDto> CreateServiceAsync(SaveServiceRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        Task<ManagedServiceDto?> UpdateServiceAsync(int serviceId, SaveServiceRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        Task<ServiceDeleteResult> DeleteServiceAsync(int serviceId, CancellationToken cancellationToken = default);

        /// <summary>Add the person with this email as a chief. Returns null when the service does not exist.</summary>
        Task<ManagedServiceDto?> AddChiefAsync(int serviceId, string email, CancellationToken cancellationToken = default);
        Task<ManagedServiceDto?> RemoveChiefAsync(int serviceId, int chiefId, CancellationToken cancellationToken = default);
    }
}
