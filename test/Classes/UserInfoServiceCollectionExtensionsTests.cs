using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Viper.Classes;
using Viper.Classes.SQLContext;

namespace Viper.test.Classes
{
    public sealed class UserInfoServiceCollectionExtensionsTests
    {
        public static TheoryData<Type> Contexts => new()
        {
            typeof(EquipmentLoanContext), typeof(IDCardsContext), typeof(KeysContext), typeof(PPSContext),
        };

        // Leaving the behavior unset makes EF warn on every query with more than one collection Include.
        [Theory]
        [MemberData(nameof(Contexts))]
        public void AddUserInfoServices_SetsSingleQueryOnEachContext(Type contextType)
        {
            var builder = WebApplication.CreateBuilder();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EquipmentLoan"] = "Server=unused",
                ["ConnectionStrings:IDCards"] = "Server=unused",
                ["ConnectionStrings:Keys"] = "Server=unused",
                ["ConnectionStrings:PPS"] = "Server=unused",
            });

            builder.AddUserInfoServices(enableDetailedErrors: false);
            using var provider = builder.Services.BuildServiceProvider();

            var options = (DbContextOptions)provider.GetRequiredService(typeof(DbContextOptions<>).MakeGenericType(contextType));
            Assert.Equal(QuerySplittingBehavior.SingleQuery, RelationalOptionsExtension.Extract(options).QuerySplittingBehavior);
        }
    }
}
