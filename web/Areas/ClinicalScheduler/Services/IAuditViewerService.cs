using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>Filters for the student request audit log. Dates are inclusive days.</summary>
    public record RequestAuditFilter(string? Section, string? Student, string? ModifiedBy, string? Search, DateTime? From, DateTime? To);

    /// <summary>Filters for the management-tool audit log. Dates are inclusive days.</summary>
    public record AdminAuditFilter(string? Area, int? RotationId, string? ModifiedBy, DateTime? From, DateTime? To);

    /// <summary>Filters for the externship request audit log. Dates are inclusive days.</summary>
    public record ExternalRequestAuditFilter(int? GradYear, string? Area, string? Action, string? Student, DateTime? From, DateTime? To);

    /// <summary>
    /// Read side of the request, admin and externship request audit logs (the schedule log lives in
    /// IScheduleAuditService). Each log returns at most MaxRows entries, newest first.
    /// </summary>
    public interface IAuditViewerService
    {
        Task<List<RequestAuditEntryDto>> GetRequestAuditAsync(RequestAuditFilter filter, CancellationToken cancellationToken = default);
        Task<List<string>> GetRequestAuditSectionsAsync(CancellationToken cancellationToken = default);
        Task<List<AuditModifierDto>> GetRequestAuditPeopleAsync(bool modifiers, CancellationToken cancellationToken = default);

        Task<List<AdminAuditEntryDto>> GetAdminAuditAsync(AdminAuditFilter filter, CancellationToken cancellationToken = default);
        Task<List<string>> GetAdminAuditAreasAsync(CancellationToken cancellationToken = default);
        Task<List<AuditModifierDto>> GetAdminAuditModifiersAsync(CancellationToken cancellationToken = default);
        Task<List<AuditRotationDto>> GetAdminAuditRotationsAsync(CancellationToken cancellationToken = default);

        Task<List<ExternalRequestAuditEntryDto>> GetExternalRequestAuditAsync(ExternalRequestAuditFilter filter, CancellationToken cancellationToken = default);
        Task<List<AuditAreaActionDto>> GetExternalRequestAuditActionsAsync(CancellationToken cancellationToken = default);
        Task<List<AuditModifierDto>> GetExternalRequestAuditStudentsAsync(int? gradYear, CancellationToken cancellationToken = default);
    }
}
