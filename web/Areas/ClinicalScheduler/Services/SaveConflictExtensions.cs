using Microsoft.EntityFrameworkCore;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public static class SaveConflictExtensions
    {
        /// <summary>
        /// Saves, and reports a concurrency token conflict as a rule violation the user can act on
        /// </summary>
        public static async Task SaveOrConflictAsync(this DbContext context, CancellationToken cancellationToken)
        {
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new InvalidOperationException("Someone else just changed this. Reload the page and try again.", ex);
            }
        }
    }
}
