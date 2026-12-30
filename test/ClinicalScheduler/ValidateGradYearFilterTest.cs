using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using NSubstitute;
using Viper.Areas.ClinicalScheduler.Filters;
using Viper.Areas.ClinicalScheduler.Services;

namespace Viper.test.ClinicalScheduler
{
    public class ValidateGradYearFilterTest
    {
        private const int ValidYear = 2026;
        private readonly ValidateGradYearFilter _filter;

        public ValidateGradYearFilterTest()
        {
            var gradYearService = Substitute.For<IGradYearService>();
            gradYearService.IsValidGradYearAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<int>() == ValidYear);
            _filter = new ValidateGradYearFilter(gradYearService);
        }

        private async Task<(ActionExecutingContext Context, bool NextCalled)> RunAsync(string name, object? value)
        {
            var actionContext = new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor());
            var context = new ActionExecutingContext(actionContext, [], new Dictionary<string, object?> { [name] = value }, new object());
            var nextCalled = false;
            await _filter.OnActionExecutionAsync(context, () =>
            {
                nextCalled = true;
                return Task.FromResult(new ActionExecutedContext(actionContext, [], new object()));
            });
            return (context, nextCalled);
        }

        [Theory]
        [InlineData("year")]
        [InlineData("gradYear")]
        [InlineData("selectionYear")]
        public async Task UnconfiguredYear_ReturnsBadRequest(string name)
        {
            var (context, nextCalled) = await RunAsync(name, 1999);

            Assert.IsType<BadRequestObjectResult>(context.Result);
            Assert.False(nextCalled);
        }

        [Theory]
        [InlineData("year", ValidYear)]
        [InlineData("selectionYear", ValidYear)]
        [InlineData("year", null)]
        [InlineData("rotationId", 1999)]
        public async Task ValidOmittedOrUnrelatedArgument_RunsAction(string name, int? value)
        {
            var (context, nextCalled) = await RunAsync(name, value);

            Assert.Null(context.Result);
            Assert.True(nextCalled);
        }
    }
}
