using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Base service class for Clinical Scheduler services providing common functionality
    /// </summary>
    public abstract class BaseClinicalSchedulerService
    {
        protected readonly ClinicalSchedulerContext _context;

        protected BaseClinicalSchedulerService(ClinicalSchedulerContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }
    }
}
