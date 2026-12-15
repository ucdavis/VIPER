using Microsoft.EntityFrameworkCore;
using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// Finds people by UC Davis email. As in ColdFusion, the part before the @ is matched against the AAUD mail ID,
    /// so only a UC Davis address names the right person.
    /// </summary>
    public static class CampusEmail
    {
        public const string Pattern = @"(?i)^[^@\s]+@ucdavis\.edu$";
        public const string PatternMessage = "Enter a UC Davis email address (name@ucdavis.edu).";

        public static Task<string?> FindMothraIdAsync(ClinicalSchedulerContext context, string email, CancellationToken cancellationToken)
        {
            var mailId = email.Split('@')[0].Trim();
            return context.Persons.AsNoTracking()
                .Where(p => p.IdsMailId == mailId)
                .Select(p => p.IdsMothraId)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
