using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Interface for week-related services in the Clinical Scheduler.
    /// Provides methods for retrieving week information and schedule data.
    /// </summary>
    public interface IWeekService
    {
        /// <summary>
        /// Get weeks for a specific graduation year using the vWeek view with proper week number calculation
        /// </summary>
        /// <param name="gradYear">The graduation year to get weeks for</param>
        /// <param name="includeExtendedRotation">Include weeks marked as extended rotation</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>List of weeks with proper week numbers and grad year</returns>
        Task<List<WeekDto>> GetWeeksAsync(int gradYear, bool includeExtendedRotation = true, CancellationToken cancellationToken = default);
    }
}
