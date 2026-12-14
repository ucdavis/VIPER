using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler
{
    public class GradYearServiceTest
    {
        private readonly ILogger<GradYearService> _mockLogger;
        private readonly ClinicalSchedulerContext _context;

        public GradYearServiceTest()
        {
            _mockLogger = Substitute.For<ILogger<GradYearService>>();

            // Use in-memory database for testing
            var options = new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _context = new ClinicalSchedulerContext(options);
        }

        [Fact]
        public void GradYearService_CanBeCreated()
        {
            // Arrange & Act
            var service = new GradYearService(_mockLogger, _context);

            // Assert
            Assert.NotNull(service);
        }

        [Fact]
        public void GradYearService_HasCorrectPublicMethods()
        {
            // Arrange
            var serviceType = typeof(GradYearService);

            // Act
            var methods = serviceType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.DeclaringType == serviceType)
                .Select(m => m.Name)
                .ToList();

            // Assert
            Assert.Contains("GetCurrentGradYearAsync", methods);
            Assert.Contains("GetCurrentSelectionYearAsync", methods);
            Assert.Contains("GetAvailableGradYearsAsync", methods);
        }

        [Theory]
        [InlineData(2026, true)]
        [InlineData(2027, true)]
        [InlineData(2025, false)]
        [InlineData(0, false)]
        public async Task IsValidGradYearAsync_AcceptsOnlyYearsInStatus(int year, bool expected)
        {
            // Arrange: 2027 has no weeks yet but is still a valid year to set up
            _context.Statuses.AddRange(new Status { GradYear = 2026 }, new Status { GradYear = 2027 });
            await _context.SaveChangesAsync(TestContext.Current.CancellationToken);
            var service = new GradYearService(_mockLogger, _context);

            // Act
            var result = await service.IsValidGradYearAsync(year, TestContext.Current.CancellationToken);

            // Assert
            Assert.Equal(expected, result);
        }
    }
}
