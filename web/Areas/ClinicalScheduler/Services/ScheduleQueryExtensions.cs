using Microsoft.EntityFrameworkCore;
using Viper.Models.CTS;

namespace Viper.Areas.ClinicalScheduler.Services;

/// <summary>
/// LINQ extensions shared between the Clinical Scheduler services.
/// </summary>
public static class ScheduleQueryExtensions
{
    /// <summary>The weeks' distinct term codes, as the text the Courses database stores</summary>
    public static async Task<List<string>> ToTermCodesAsync(
        this IQueryable<Viper.Models.ClinicalScheduler.WeekGradYear> weeks, CancellationToken cancellationToken)
    {
        var terms = await weeks.AsNoTracking().Select(wg => wg.Week.TermCode).Distinct().ToListAsync(cancellationToken);
        return terms.ConvertAll(t => t.ToString());
    }

    /// <summary>Filters schedule entities by the common rotation / service / week / date filters</summary>
    public static IQueryable<T> ApplyScheduleFilters<T>(
        this IQueryable<T> query,
        int? classYear,
        string? mothraId,
        int? rotationId,
        int? serviceId,
        int? weekId,
        DateTime? startDate,
        DateTime? endDate)
        where T : class, IScheduleEntity
    {
        if (classYear.HasValue)
        {
            query = query.Where(s => s.Week.WeekGradYears.Any(gy => gy.GradYear == classYear));
        }

        if (!string.IsNullOrWhiteSpace(mothraId))
        {
            query = query.Where(s => s.MothraId == mothraId);
        }

        if (rotationId.HasValue)
        {
            query = query.Where(s => s.RotationId == rotationId);
        }

        if (serviceId.HasValue)
        {
            query = query.Where(s => s.ServiceId == serviceId);
        }

        if (weekId.HasValue)
        {
            query = query.Where(s => s.WeekId == weekId);
        }

        if (startDate.HasValue)
        {
            query = query.Where(s => s.DateEnd >= startDate);
        }

        if (endDate.HasValue)
        {
            query = query.Where(s => s.DateStart <= endDate);
        }

        return query;
    }
}
