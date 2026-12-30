using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Grad year settings (table Status), creating the next grad year, and the weeks of a year.
    /// Rule violations throw InvalidOperationException with a message for the user.
    /// </summary>
    public interface IYearSettingsService
    {
        Task<List<YearSettingsDto>> GetYearsAsync(CancellationToken cancellationToken = default);

        /// <summary>What the CRNs and week count of a year should be, to check the saved values against.</summary>
        Task<ExpectedYearSettingsDto> GetExpectedAsync(int gradYear, CancellationToken cancellationToken = default);

        /// <summary>Update an existing year. Returns null when the year does not exist.</summary>
        Task<YearSettingsDto?> UpdateYearAsync(int gradYear, UpdateYearSettingsRequest request, CancellationToken cancellationToken = default);

        /// <summary>Create the next grad year in one transaction, as ColdFusion's rollover does.</summary>
        Task<RolloverResultDto> RolloverAsync(RolloverRequest request, string modifiedByMothraId, CancellationToken cancellationToken = default);

        Task<List<ManagedWeekDto>> GetWeeksAsync(int gradYear, CancellationToken cancellationToken = default);

        /// <summary>Update a week of the grad year. Returns null when the week is not in that year.</summary>
        Task<ManagedWeekDto?> UpdateWeekAsync(int gradYear, int weekId, UpdateWeekRequest request, CancellationToken cancellationToken = default);
    }
}
