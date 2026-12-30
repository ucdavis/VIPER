using Viper.Classes;
using Viper.Classes.SQLContext;

namespace Viper.Areas.ClinicalScheduler.Services
{
    public class ClinicalSchedulerNavMenu
    {
        private readonly RAPSContext _rapsContext;
        private readonly ISchedulePermissionService _permissionService;

        public ClinicalSchedulerNavMenu(RAPSContext context, ISchedulePermissionService permissionService)
        {
            _rapsContext = context;
            _permissionService = permissionService;
        }

        // Keep in step with the manage routes in VueApp/src/ClinicalScheduler/router/routes.ts
        private static readonly (string Text, string Path)[] ManagementPages =
        [
            ("Year & Didactic Settings", "manage/year-settings"),
            ("Weeks", "manage/weeks"),
            ("Services", "manage/services"),
            ("Rotations", "manage/rotations"),
            ("Weekly Preferences", "manage/weekly-prefs"),
            ("Core Services", "manage/core-services"),
            ("Templates", "manage/templates"),
            ("Audit Trail", "audit"),
            ("Visiting Students", "manage/visiting-students"),
            ("External Evaluations", "manage/external-evaluations"),
            ("Welcome Letters", "manage/welcome-letters"),
        ];

        public async Task<NavMenu> Nav(CancellationToken cancellationToken = default)
        {
            var oldViperUrl = HttpHelper.GetOldViperRootURL();
            var userHelper = new UserHelper();
            var user = userHelper.GetCurrentUser();
            var hasAccess = userHelper.HasPermission(_rapsContext, user, ClinicalSchedulePermissions.Base);
            var capabilities = await _permissionService.GetCapabilitiesAsync(cancellationToken);

            var nav = new List<NavMenuItem>
            {
                new NavMenuItem { MenuItemText = "Clinical Scheduler", IsHeader = true }
            };

            if (hasAccess)
            {
                nav.Add(new NavMenuItem { MenuItemText = "Clinical Scheduler 2.0", MenuItemURL = "~/ClinicalScheduler/" });

                // Only show the sub-views the user can actually open. These checks mirror the
                // client-side canAccessRotationView / canAccessClinicianView getters so the nav
                // does not advertise a view that the Vue app will reject with "Access Denied".
                if (await _permissionService.CanAccessRotationViewAsync(cancellationToken))
                {
                    nav.Add(new NavMenuItem { MenuItemText = "Schedule by Rotation", MenuItemURL = "~/ClinicalScheduler/rotation", IndentLevel = 1 });
                }

                if (await _permissionService.CanAccessClinicianViewAsync(cancellationToken))
                {
                    var clinicianLabel = await _permissionService.GetClinicianViewLabelAsync(cancellationToken);
                    nav.Add(new NavMenuItem { MenuItemText = clinicianLabel, MenuItemURL = "~/ClinicalScheduler/clinician", IndentLevel = 1 });
                }

                nav.Add(new NavMenuItem { MenuItemText = "Clinical Scheduler 1.0", MenuItemURL = $"{oldViperUrl}/clinicalScheduler/" });

                if (capabilities.Manage)
                {
                    nav.Add(new NavMenuItem { MenuItemText = "Management", IsHeader = true });
                    foreach (var (text, path) in ManagementPages)
                    {
                        nav.Add(new NavMenuItem { MenuItemText = text, MenuItemURL = $"~/ClinicalScheduler/{path}", IndentLevel = 1 });
                    }
                }

            }

            return new NavMenu("Clinical Scheduler", nav);
        }
    }
}
