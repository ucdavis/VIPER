using System.Linq.Expressions;
using Viper.Areas.Effort.Models.Entities;
using Viper.Classes.Utilities;

namespace Viper.Areas.Effort.Helpers;

public static class EffortPersonQueryExtensions
{
    /// <summary>
    /// Instructors whose effort department or any report unit is in the list, as VIPER 1
    /// did. ReportUnit can hold several comma-separated codes.
    /// </summary>
    public static IQueryable<EffortPerson> InDepartments(this IQueryable<EffortPerson> query, IReadOnlyCollection<string> departments)
    {
        Expression<Func<EffortPerson, bool>> inDepartment = p => departments.Contains(p.EffortDept);

        return query.Where(departments
            .Select(d => $",{d},")
            .Aggregate(inDepartment, (match, unit) => match.Or(p => ("," + (p.ReportUnit ?? "").Replace(" ", "") + ",").Contains(unit))));
    }
}
