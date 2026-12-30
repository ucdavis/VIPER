using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Classes.SQLContext;
using Viper.Models.ClinicalScheduler;
using Viper.Models.Courses;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>The Banner courses offered to the rotation editor, and the course number rule</summary>
    public sealed class RotationManagementChecksTest
    {
        [Fact]
        public async Task GetCourses_ListsEachRecentDvmOrVetCourseOnce_WithItsLatestTitle()
        {
            var ct = TestContext.Current.CancellationToken;
            await using var context = new ClinicalSchedulerContext(new DbContextOptionsBuilder<ClinicalSchedulerContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            await using var courses = new CoursesContext(new DbContextOptionsBuilder<CoursesContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            var year = DateTime.Today.Year;
            context.Weeks.AddRange(NewWeek(1, 200002), NewWeek(2, 200004));
            context.WeekGradYears.AddRange(
                new WeekGradYear { WeekId = 1, GradYear = year, WeekNum = 1 },
                new WeekGradYear { WeekId = 2, GradYear = year + 1, WeekNum = 1 });
            await context.SaveChangesAsync(ct);
            courses.Baseinfos.AddRange(
                NewCourse("1", "200002", "DVM", "450 ", "Old title"),
                NewCourse("2", "200004", "DVM", "450 ", "Cardiology "),
                NewCourse("3", "200004", "VET", "440", "Business"),
                NewCourse("4", "200004", "ABC", "450", "Other subject"),
                NewCourse("5", "199002", "DVM", "451", "Old term"));
            await courses.SaveChangesAsync(ct);
            var service = new RotationManagementService(context, courses, null!);

            var result = await service.GetCoursesAsync(ct);

            Assert.Equal(new[] { "DVM 450 Cardiology", "VET 440 Business" },
                result.Select(c => $"{c.SubjectCode} {c.CourseNumber} {c.Title}").Order().ToArray());
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("", true)]
        [InlineData("450", true)]
        [InlineData("43A", false)]
        [InlineData("4.5", false)]
        public void CourseNumber_MustBeDigits(string? courseNumber, bool valid)
        {
            var request = new SaveRotationRequest { Name = "A", Abbreviation = "A", ServiceId = 1, CourseNumber = courseNumber };

            Assert.Equal(valid, Validator.TryValidateObject(request, new ValidationContext(request), [], validateAllProperties: true));
        }

        private static Week NewWeek(int id, int termCode) =>
            new() { WeekId = id, TermCode = termCode, DateStart = DateTime.Today, DateEnd = DateTime.Today.AddDays(6) };

        private static Baseinfo NewCourse(string key, string term, string subject, string number, string title) => new()
        {
            BaseinfoPkey = key,
            BaseinfoTermCode = term,
            BaseinfoCrn = key,
            BaseinfoSubjCode = subject,
            BaseinfoCrseNumb = number,
            BaseinfoSeqNumb = "001",
            BaseinfoTitle = title,
            BaseinfoUnitType = "F",
            BaseinfoCollCode = "VM",
            BaseinfoDeptCode = "X",
            BaseinfoXlistFlag = "",
            BaseinfoXlistGroup = "",
        };
    }
}
