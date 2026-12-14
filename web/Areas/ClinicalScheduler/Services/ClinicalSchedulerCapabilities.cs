namespace Viper.Areas.ClinicalScheduler.Services
{
    /// <summary>
    /// What the current user may do in the Clinical Scheduler, mapped from RAPS permissions the way
    /// ColdFusion's hasPermission() does. Resource rules (service chief, selection window, being on a
    /// schedule) are checked separately in SchedulePermissionService.
    /// </summary>
    public sealed record ClinicalSchedulerCapabilities
    {
        public bool Access { get; init; }
        public bool Manage { get; init; }
        public bool ViewOwnSchedule { get; init; }
        public bool ViewStudentSchedules { get; init; }
        public bool ViewClinicianSchedules { get; init; }
        public bool ViewRotationSchedules { get; init; }
        public bool ViewAccommodationSchedules { get; init; }
        public bool EditOwnSchedule { get; init; }
        public bool EditStudentSchedules { get; init; }
        public bool EditClinicianSchedules { get; init; }
        public bool EditServiceSchedule { get; init; }
        public bool SelectPrimaryEvaluator { get; init; }
        public bool StudentSelection { get; init; }
        public bool ExternalRequestStudent { get; init; }
        public bool ExternalRequestApprover { get; init; }
        public bool ExternalRequestAdmin { get; init; }
        public bool ExternshipTracking { get; init; }
        public bool Reports { get; init; }
        public bool ExternshipReports { get; init; }

        /// <summary>
        /// Maps a user's permission names to capabilities. Manage (or the V2-only Admin) passes everything
        /// except ColdFusion's special cases: own schedule, student selection and the student external request.
        /// </summary>
        public static ClinicalSchedulerCapabilities FromPermissions(IEnumerable<string> permissions)
        {
            var held = new HashSet<string>(permissions, StringComparer.OrdinalIgnoreCase);
            bool Has(string permission) => held.Contains(permission);

            var manage = Has(ClinicalSchedulePermissions.Manage) || Has(ClinicalSchedulePermissions.Admin);
            bool Grant(params string[] any) => manage || any.Any(Has);

            return new ClinicalSchedulerCapabilities
            {
                Access = Grant(ClinicalSchedulePermissions.Base),
                Manage = manage,
                ViewOwnSchedule = Has(ClinicalSchedulePermissions.ViewOwn),
                ViewStudentSchedules = Grant(ClinicalSchedulePermissions.ViewStudents),
                ViewClinicianSchedules = Grant(ClinicalSchedulePermissions.ViewClinicians),
                ViewRotationSchedules = Grant(ClinicalSchedulePermissions.ViewRotSchedules, ClinicalSchedulePermissions.ViewRotSchedulesDvmStudent),
                ViewAccommodationSchedules = Grant(ClinicalSchedulePermissions.ViewAccommodationSchedules),
                EditOwnSchedule = Grant(ClinicalSchedulePermissions.EditOwnSchedule),
                EditStudentSchedules = Grant(ClinicalSchedulePermissions.EditStdSchedules),
                EditClinicianSchedules = Grant(ClinicalSchedulePermissions.EditClnSchedules),
                EditServiceSchedule = manage || held.Any(p => p.StartsWith(ClinicalSchedulePermissions.EditServicePrefix, StringComparison.OrdinalIgnoreCase)),
                SelectPrimaryEvaluator = Grant(ClinicalSchedulePermissions.SelectPrimaryEvaluator),
                StudentSelection = Has(ClinicalSchedulePermissions.Select),
                ExternalRequestStudent = Has(ClinicalSchedulePermissions.ExternalRequestStd),
                ExternalRequestApprover = Grant(ClinicalSchedulePermissions.ExternalRequestApprover),
                ExternalRequestAdmin = Grant(ClinicalSchedulePermissions.ExternalRequestAdmin),
                ExternshipTracking = Grant(ClinicalSchedulePermissions.ExternshipTracking),
                Reports = Grant(ClinicalSchedulePermissions.Reports),
                ExternshipReports = Grant(ClinicalSchedulePermissions.ExternshipReports),
            };
        }
    }
}
