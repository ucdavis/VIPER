using Microsoft.Extensions.Logging;
using MockQueryable.NSubstitute;
using NSubstitute;
using Viper.Areas.ClinicalScheduler.Services;
using Viper.Models.AAUD;
using Viper.Models.ClinicalScheduler;
using Viper.Models.RAPS;

namespace Viper.test.ClinicalScheduler
{
    /// <summary>
    /// Resource rules ported from ColdFusion: service chiefs edit only their own rotations, and
    /// student selection closes at Status.CloseDate.
    /// </summary>
    [Collection(HttpHelperCacheCollection.Name)]
    public class SchedulePermissionRulesTest : ClinicalSchedulerTestBase
    {
        private const int SelectionYear = 2027;
        private readonly SchedulePermissionService _service;

        public SchedulePermissionRulesTest()
        {
            _service = new SchedulePermissionService(Context, MockRapsContext,
                Substitute.For<ILogger<SchedulePermissionService>>(), MockUserHelper);
        }

        private void SetupServiceChief(int serviceId, bool serviceActive)
        {
            var chiefs = new List<ServiceChief>
            {
                new() { Id = 1, MothraId = TestUserMothraId, ServiceId = serviceId },
                new() { Id = 2, MothraId = "otheruser", ServiceId = CardiologyServiceId },
            }.BuildMockDbSet();
            MockContext.ServiceChiefs.Returns(chiefs);
            var services = new List<Service>
            {
                new() { ServiceId = CardiologyServiceId, ServiceName = "Cardiology", Active = true },
                new() { ServiceId = SurgeryServiceId, ServiceName = "Surgery", Active = serviceActive },
            }.BuildMockDbSet();
            MockContext.Services.Returns(services);
        }

        private void SetupSelectionCloseDate(DateTime closeDate)
        {
            var statuses = new List<Viper.Models.ClinicalScheduler.Status>
            {
                new() { GradYear = SelectionYear, CloseDate = closeDate },
            }.BuildMockDbSet();
            MockContext.Statuses.Returns(statuses);
        }

        [Fact]
        public async Task ServiceChief_CanEditOwnServiceRotation()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            SetupServiceChief(SurgeryServiceId, serviceActive: true);

            Assert.True(await _service.IsServiceChiefForRotationAsync(SurgeryRotationId, TestContext.Current.CancellationToken));
            Assert.True(await _service.HasEditPermissionForRotationAsync(SurgeryRotationId, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ServiceChief_CannotEditAnotherServiceRotation()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            SetupServiceChief(SurgeryServiceId, serviceActive: true);

            Assert.False(await _service.IsServiceChiefForRotationAsync(CardiologyRotationId, TestContext.Current.CancellationToken));
            Assert.False(await _service.HasEditPermissionForRotationAsync(CardiologyRotationId, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ServiceChief_OwnServiceIsInDiscoveryData()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            SetupServiceChief(SurgeryServiceId, serviceActive: true);
            var ct = TestContext.Current.CancellationToken;

            var editable = await _service.GetUserEditableServicesAsync(ct);
            var perService = await _service.GetUserServicePermissionsAsync(ct);

            Assert.Equal([SurgeryServiceId], editable.Select(s => s.ServiceId));
            Assert.True(perService[SurgeryServiceId]);
            Assert.False(perService[CardiologyServiceId]);
            Assert.True(await _service.CanAccessRotationViewAsync(ct));
        }

        [Fact]
        public async Task ServiceChief_OfInactiveService_CannotEdit()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            SetupServiceChief(SurgeryServiceId, serviceActive: false);

            Assert.False(await _service.HasEditPermissionForRotationAsync(SurgeryRotationId, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task ServiceChief_UnknownRotation_IsFalse()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            SetupServiceChief(SurgeryServiceId, serviceActive: true);

            Assert.False(await _service.IsServiceChiefForRotationAsync(999, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task StudentSelection_WithSelectBeforeCloseDate_IsOpen()
        {
            SetupUserWithPermissions(TestUserMothraId, [ClinicalSchedulePermissions.Select]);
            SetupSelectionCloseDate(DateTime.Now.AddDays(1));

            Assert.True(await _service.CanAccessStudentSelectionAsync(SelectionYear, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task StudentSelection_AfterCloseDate_IsClosed()
        {
            SetupUserWithPermissions(TestUserMothraId, [ClinicalSchedulePermissions.Select]);
            SetupSelectionCloseDate(DateTime.Now.AddMinutes(-1));

            Assert.False(await _service.CanAccessStudentSelectionAsync(SelectionYear, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task StudentSelection_WithoutSelectPermission_IsClosed()
        {
            SetupUserWithPermissions(TestUserMothraId, [ClinicalSchedulePermissions.Manage]);
            SetupSelectionCloseDate(DateTime.Now.AddDays(1));

            Assert.False(await _service.CanAccessStudentSelectionAsync(SelectionYear, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task StudentSelection_UnknownYear_IsClosed()
        {
            SetupUserWithPermissions(TestUserMothraId, [ClinicalSchedulePermissions.Select]);
            SetupSelectionCloseDate(DateTime.Now.AddDays(1));

            Assert.False(await _service.CanAccessStudentSelectionAsync(SelectionYear + 1, TestContext.Current.CancellationToken));
        }

        [Fact]
        public async Task GetCapabilitiesAsync_MapsCurrentUsersPermissions()
        {
            SetupUserWithPermissions(TestUserMothraId, []);
            MockUserHelper.GetAllPermissions(MockRapsContext, Arg.Any<AaudUser>()).Returns(
            [
                new TblPermission { Permission = ClinicalSchedulePermissions.Reports },
                new TblPermission { Permission = CardiologyEditPermission },
            ]);

            var capabilities = await _service.GetCapabilitiesAsync(TestContext.Current.CancellationToken);

            Assert.True(capabilities.Reports);
            Assert.True(capabilities.EditServiceSchedule);
            Assert.False(capabilities.Manage);
        }

        [Fact]
        public async Task GetCapabilitiesAsync_NoUser_GrantsNothing()
        {
            SetupNullUser();

            var capabilities = await _service.GetCapabilitiesAsync(TestContext.Current.CancellationToken);

            Assert.Equal(new ClinicalSchedulerCapabilities(), capabilities);
        }
    }
}
