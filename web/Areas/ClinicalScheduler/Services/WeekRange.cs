using Microsoft.EntityFrameworkCore;
using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public static class WeekRange
    {
        /// <summary>
        /// The week numbers of a start and end week; throws when either is outside the grad year or they are out of order
        /// </summary>
        public static async Task<(int StartNum, int EndNum)> ValidateAsync(ClinicalSchedulerContext context, int gradYear, int startWeekId, int endWeekId, CancellationToken cancellationToken)
        {
            var weekNums = await context.WeekGradYears.AsNoTracking()
                .Where(wg => wg.GradYear == gradYear && (wg.WeekId == startWeekId || wg.WeekId == endWeekId))
                .ToDictionaryAsync(wg => wg.WeekId, wg => wg.WeekNum, cancellationToken);
            if (!weekNums.TryGetValue(startWeekId, out var startNum) || !weekNums.TryGetValue(endWeekId, out var endNum))
            {
                throw new InvalidOperationException($"Choose start and end weeks from grad year {gradYear}.");
            }
            if (startNum > endNum)
            {
                throw new InvalidOperationException("The end week must not be before the start week.");
            }
            return (startNum, endNum);
        }
    }
}
