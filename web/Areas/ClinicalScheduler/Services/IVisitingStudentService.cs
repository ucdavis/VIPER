using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports ColdFusion's manage visiting students page: visitors with UC Davis accounts and external students
    /// without, and promoting an external student once they have an account.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IVisitingStudentService
    {
        Task<List<PersonOptionDto>> SearchPeopleAsync(string search, CancellationToken cancellationToken = default);

        Task<List<VisitorDto>> GetVisitorsAsync(int gradYear, CancellationToken cancellationToken = default);
        Task<VisitorDto?> AddVisitorAsync(int gradYear, SaveVisitorRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        Task<VisitorDto?> UpdateVisitorAsync(int gradYear, int id, SaveVisitorRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        Task<bool> RemoveVisitorAsync(int gradYear, int id, string modifiedByMothraId, CancellationToken cancellationToken = default);

        Task<List<ExternalStudentDto>> GetExternalStudentsAsync(int gradYear, bool includePromoted, CancellationToken cancellationToken = default);
        Task<ExternalStudentDto?> SaveExternalStudentAsync(int gradYear, int? id, SaveExternalStudentRequest request, CancellationToken cancellationToken = default);
        Task<bool> DeleteExternalStudentAsync(int gradYear, int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Link an external student to their UC Davis account: add them as a visitor and move their schedule to the account
        /// </summary>
        Task<ExternalStudentDto?> PromoteAsync(int gradYear, int id, string campusEmail, string modifiedByMothraId, CancellationToken cancellationToken = default);
    }
}
