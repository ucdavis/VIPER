using MockQueryable.NSubstitute;
using NSubstitute;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;

namespace Viper.test.ClinicalScheduler.Setup
{
    /// <summary>
    /// Test data setup for Person entities in Clinical Scheduler tests
    /// </summary>
    internal static class SetupClinicalSchedulerPeople
    {
        public static readonly List<Person> TestPeople = new()
        {
            new Person
            {
                IdsMothraId = "test123",
                PersonDisplayFirstName = "Test",
                PersonDisplayLastName = "User",
                PersonDisplayFullName = "User, Test",
                IdsMailId = "test@example.com"
            },
            new Person
            {
                IdsMothraId = "currentuser",
                PersonDisplayFirstName = "Current",
                PersonDisplayLastName = "User",
                PersonDisplayFullName = "User, Current",
                IdsMailId = "current@example.com"
            },
            new Person
            {
                IdsMothraId = "otheruser",
                PersonDisplayFirstName = "Other",
                PersonDisplayLastName = "User",
                PersonDisplayFullName = "User, Other",
                IdsMailId = "other@example.com"
            },
            new Person
            {
                IdsMothraId = "primaryeval",
                PersonDisplayFirstName = "Primary",
                PersonDisplayLastName = "Evaluator",
                PersonDisplayFullName = "Evaluator, Primary",
                IdsMailId = "primary@example.com"
            },
            new Person
            {
                IdsMothraId = "secondaryeval",
                PersonDisplayFirstName = "Secondary",
                PersonDisplayLastName = "Evaluator",
                PersonDisplayFullName = "Evaluator, Secondary",
                IdsMailId = "secondary@example.com"
            }
        };

        /// <summary>
        /// Sets up the Persons DbSet mock with test data
        /// </summary>
        public static void SetupPersonsTable(ClinicalSchedulerContext mockContext)
        {
            var mockDbSet = TestPeople.BuildMockDbSet();
            mockContext.Persons.Returns(mockDbSet);
        }
    }
}
