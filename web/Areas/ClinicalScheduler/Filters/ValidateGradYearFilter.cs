using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Viper.Areas.ClinicalScheduler.Models;
using Viper.Areas.ClinicalScheduler.Services;

namespace Viper.Areas.ClinicalScheduler.Filters
{
    /// <summary>
    /// Rejects with 400 any year, gradYear or selectionYear action argument that is not configured in the
    /// Status table, so every year-scoped Clinical Scheduler endpoint validates its year the same way.
    /// </summary>
    public class ValidateGradYearFilter : IAsyncActionFilter
    {
        private static readonly string[] YearArgumentNames = ["year", "gradYear", "selectionYear"];

        private readonly IGradYearService _gradYearService;

        public ValidateGradYearFilter(IGradYearService gradYearService)
        {
            _gradYearService = gradYearService;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            foreach (var name in YearArgumentNames)
            {
                if (context.ActionArguments.TryGetValue(name, out var value) && value is int year
                    && !await _gradYearService.IsValidGradYearAsync(year, context.HttpContext.RequestAborted))
                {
                    context.Result = new BadRequestObjectResult(new ErrorResponse(
                        ErrorCodes.ValidationError, $"{name} {year} is not a configured grad year."));
                    return;
                }
            }

            await next();
        }
    }
}
