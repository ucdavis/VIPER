using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Ports ColdFusion's manage rotations, rotation weekly preferences and grade mode pages.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IRotationManagementService
    {
        Task<List<ManagedRotationDto>> GetRotationsAsync(CancellationToken cancellationToken = default);
        /// <summary>Recent DVM and VET courses in Banner, to check a rotation's course against</summary>
        Task<List<RotationCourseDto>> GetCoursesAsync(CancellationToken cancellationToken = default);
        /// <summary>Each rotation's grade mode summary for the year, for the rotations list</summary>
        Task<List<RotationGradeModesDto>> GetGradeModesAsync(int gradYear, CancellationToken cancellationToken = default);
        Task<ManagedRotationDto> CreateRotationAsync(SaveRotationRequest request, CancellationToken cancellationToken = default);
        Task<ManagedRotationDto?> UpdateRotationAsync(int rotId, SaveRotationRequest request, CancellationToken cancellationToken = default);

        Task<RotationWeeklyPrefsDto?> GetWeeklyPrefsAsync(int rotId, int gradYear, CancellationToken cancellationToken = default);
        Task<RotationWeeklyPrefsDto?> UpdateWeeklyPrefsAsync(int rotId, int gradYear, UpdateWeeklyPrefsRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);

        /// <summary>Set the grade mode of every week of the year that its block does not override</summary>
        Task<RotationWeeklyPrefsDto?> SetRotationGradeModeAsync(int rotId, int gradYear, string gradeMode, string modifiedByMothraId, CancellationToken cancellationToken = default);

        /// <summary>Override the grade mode of the block starting at this week, or with null return it to the rotation's</summary>
        Task<RotationWeeklyPrefsDto?> SetBlockGradeModeAsync(int rotId, int gradYear, int startWeekId, string? gradeMode, string modifiedByMothraId, CancellationToken cancellationToken = default);
    }
}
