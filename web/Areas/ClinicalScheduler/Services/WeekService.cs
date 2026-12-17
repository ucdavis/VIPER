using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Extensions;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Service for handling week data using the vWeek view which contains grad year and week number calculations
    /// Provides access to properly calculated week numbers and grad year associations
    /// </summary>
    public class WeekService : BaseClinicalSchedulerService, IWeekService
    {
        private readonly ILogger<WeekService> _logger;

        public WeekService(ILogger<WeekService> logger, ClinicalSchedulerContext context) : base(context)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Gets weeks for a specific grad year using the vWeek view directly
        /// Returns weeks with proper academic week numbering and year associations
        /// </summary>
        /// <param name="gradYear">The graduation year to get weeks for</param>
        /// <param name="includeExtendedRotation">Whether to include extended rotation weeks</param>
        /// <param name="cancellationToken">Cancellation token for async operations</param>
        /// <returns>List of weeks with proper week numbers and grad year</returns>
        public async Task<List<WeekDto>> GetWeeksAsync(int gradYear, bool includeExtendedRotation = true, CancellationToken cancellationToken = default)
        {
            try
            {
                var query = _context.VWeeks
                    .AsNoTracking()
                    .Where(w => w.GradYear == gradYear);

                if (!includeExtendedRotation)
                {
                    query = query.Where(w => !w.ExtendedRotation);
                }

                // Query the view directly - no deduplication needed since we're filtering by grad year
                var weeks = await query
                    .OrderBy(w => w.WeekNum)
                    .ToListAsync(cancellationToken);

                _logger.LogInformation("Retrieved {Count} weeks for grad year {GradYear}, includeExtendedRotation: {IncludeExtendedRotation}",
                    weeks.Count, gradYear, includeExtendedRotation);
                return weeks.ToDto();
            }
            catch (Exception ex) when (ex is DbUpdateException or SqlException or InvalidOperationException)
            {
                _logger.LogError(ex, "Error retrieving weeks for grad year {GradYear}: {ErrorMessage}", gradYear, ex.Message);
                throw new InvalidOperationException($"Failed to retrieve weeks for graduation year {gradYear}", ex);
            }
        }
    }
}
