using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler
{
    public class ServiceManagementChecksTest
    {
        [Fact]
        public async Task GetServices_NamesWhoLastModifiedEachService()
        {
            var ct = TestContext.Current.CancellationToken;
            await using var context = new ClinicalSchedulerContext(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            context.Services.AddRange(
                new Service { ServiceId = 1, ServiceName = "Surgery", ModifiedBy = "m1" },
                new Service { ServiceId = 2, ServiceName = "Untouched" });
            context.Persons.Add(new Person { IdsMothraId = "m1", IdsMailId = "jdoe", PersonDisplayFullName = "Doe, Jane", PersonDisplayFirstName = "Jane", PersonDisplayLastName = "Doe" });
            await context.SaveChangesAsync(ct);

            var services = await new ServiceManagementService(context).GetServicesAsync(cancellationToken: ct);

            Assert.Equal(new[] { "Doe, Jane", null }, services.Select(s => s.ModifiedByName));
        }

        [Theory]
        [InlineData(null, new[] { 1, 2, 3 })]
        [InlineData(true, new[] { 1 })]
        [InlineData(false, new[] { 2, 3 })]
        public async Task GetServices_FiltersByActive(bool? active, int[] expected)
        {
            var ct = TestContext.Current.CancellationToken;
            await using var context = new ClinicalSchedulerContext(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
            context.Services.AddRange(
                new Service { ServiceId = 1, ServiceName = "A", Active = true },
                new Service { ServiceId = 2, ServiceName = "B", Active = false },
                new Service { ServiceId = 3, ServiceName = "C", Active = null });
            await context.SaveChangesAsync(ct);

            var services = await new ServiceManagementService(context).GetServicesAsync(active, ct);

            Assert.Equal(expected, services.Select(s => s.ServiceId));
        }
    }
}
