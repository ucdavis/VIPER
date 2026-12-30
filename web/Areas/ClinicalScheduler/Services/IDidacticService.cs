using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports the didactic dates and options of ColdFusion's manage/inc_yearSettings.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IDidacticService
    {
        Task<List<PrimaryEmphasisDto>> GetPrimaryEmphasesAsync(CancellationToken cancellationToken = default);
        Task<List<DidacticDto>> GetDidacticsAsync(int gradYear, CancellationToken cancellationToken = default);
        /// <summary>The VET courses in the terms of the grad year's weeks, to choose from and check didactics against</summary>
        Task<List<DidacticCourseDto>> GetCoursesAsync(int gradYear, CancellationToken cancellationToken = default);
        /// <summary>Adds a didactic when the id is null. Returns null when the didactic is not in the grad year</summary>
        Task<DidacticDto?> SaveDidacticAsync(int gradYear, int? id, SaveDidacticRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);
        /// <summary>Returns false when the didactic is not in the grad year</summary>
        Task<bool> DeleteDidacticAsync(int gradYear, int id, string modifiedByMothraId, CancellationToken cancellationToken = default);
    }
}
