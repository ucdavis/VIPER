using Viper.Areas.ClinicalScheduler.Services;

namespace Viper.test.ClinicalScheduler
{
    public class ClinicalSchedulerCapabilitiesTest
    {
        private static ClinicalSchedulerCapabilities Map(params string[] permissions) =>
            ClinicalSchedulerCapabilities.FromPermissions(permissions);

        public static TheoryData<string, string> SinglePermissionMappings => new()
        {
            { ClinicalSchedulePermissions.Base, nameof(ClinicalSchedulerCapabilities.Access) },
            { ClinicalSchedulePermissions.ViewOwn, nameof(ClinicalSchedulerCapabilities.ViewOwnSchedule) },
            { ClinicalSchedulePermissions.ViewStudents, nameof(ClinicalSchedulerCapabilities.ViewStudentSchedules) },
            { ClinicalSchedulePermissions.ViewClinicians, nameof(ClinicalSchedulerCapabilities.ViewClinicianSchedules) },
            { ClinicalSchedulePermissions.ViewRotSchedules, nameof(ClinicalSchedulerCapabilities.ViewRotationSchedules) },
            { ClinicalSchedulePermissions.ViewRotSchedulesDvmStudent, nameof(ClinicalSchedulerCapabilities.ViewRotationSchedules) },
            { ClinicalSchedulePermissions.ViewAccommodationSchedules, nameof(ClinicalSchedulerCapabilities.ViewAccommodationSchedules) },
            { ClinicalSchedulePermissions.EditOwnSchedule, nameof(ClinicalSchedulerCapabilities.EditOwnSchedule) },
            { ClinicalSchedulePermissions.EditStdSchedules, nameof(ClinicalSchedulerCapabilities.EditStudentSchedules) },
            { ClinicalSchedulePermissions.EditClnSchedules, nameof(ClinicalSchedulerCapabilities.EditClinicianSchedules) },
            { "SVMSecure.ClnSched.Edit.Cardio", nameof(ClinicalSchedulerCapabilities.EditServiceSchedule) },
            { ClinicalSchedulePermissions.SelectPrimaryEvaluator, nameof(ClinicalSchedulerCapabilities.SelectPrimaryEvaluator) },
            { ClinicalSchedulePermissions.Select, nameof(ClinicalSchedulerCapabilities.StudentSelection) },
            { ClinicalSchedulePermissions.ExternalRequestStd, nameof(ClinicalSchedulerCapabilities.ExternalRequestStudent) },
            { ClinicalSchedulePermissions.ExternalRequestApprover, nameof(ClinicalSchedulerCapabilities.ExternalRequestApprover) },
            { ClinicalSchedulePermissions.ExternalRequestAdmin, nameof(ClinicalSchedulerCapabilities.ExternalRequestAdmin) },
            { ClinicalSchedulePermissions.ExternshipTracking, nameof(ClinicalSchedulerCapabilities.ExternshipTracking) },
            { ClinicalSchedulePermissions.Reports, nameof(ClinicalSchedulerCapabilities.Reports) },
            { ClinicalSchedulePermissions.ExternshipReports, nameof(ClinicalSchedulerCapabilities.ExternshipReports) },
        };

        private static Dictionary<string, bool> Flags(ClinicalSchedulerCapabilities capabilities) =>
            typeof(ClinicalSchedulerCapabilities).GetProperties()
                .Where(p => p.PropertyType == typeof(bool))
                .ToDictionary(p => p.Name, p => (bool)p.GetValue(capabilities)!);

        [Theory]
        [MemberData(nameof(SinglePermissionMappings))]
        public void FromPermissions_SinglePermission_GrantsOnlyItsCapability(string permission, string capability)
        {
            var granted = Flags(Map(permission)).Where(f => f.Value).Select(f => f.Key);

            Assert.Equal([capability], granted);
        }

        [Fact]
        public void FromPermissions_NoPermissions_GrantsNothing()
        {
            Assert.DoesNotContain(true, Flags(Map()).Values);
        }

        [Theory]
        [InlineData(ClinicalSchedulePermissions.Manage)]
        [InlineData(ClinicalSchedulePermissions.Admin)]
        public void FromPermissions_Manage_PassesEverythingExceptColdFusionSpecialCases(string permission)
        {
            var flags = Flags(Map(permission));
            var specialCases = new[]
            {
                nameof(ClinicalSchedulerCapabilities.ViewOwnSchedule),
                nameof(ClinicalSchedulerCapabilities.StudentSelection),
                nameof(ClinicalSchedulerCapabilities.ExternalRequestStudent),
            };

            Assert.All(flags.Where(f => !specialCases.Contains(f.Key)), f => Assert.True(f.Value, f.Key));
            Assert.All(specialCases, name => Assert.False(flags[name], name));
        }

        [Fact]
        public void FromPermissions_IgnoresCase()
        {
            Assert.True(Map("svmsecure.clnsched.manage").Manage);
            Assert.True(Map("SVMSecure.ClnSched.ViewAccommodationSchedules").ViewAccommodationSchedules);
        }

        [Fact]
        public void FromPermissions_EditPrefixWithoutService_DoesNotGrantServiceSchedule()
        {
            Assert.False(Map("SVMSecure.ClnSched.EditOwnSchedule").EditServiceSchedule);
        }
    }
}
