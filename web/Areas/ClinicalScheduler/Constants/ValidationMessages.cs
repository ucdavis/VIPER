namespace Viper.Areas.ClinicalScheduler.Constants
{
    public static class ValidationMessages
    {
        public const string InstructorScheduleIdRequired = "InstructorScheduleId must be a positive integer";
        public const string MothraIdRequired = "MothraID is required";
        public const string WeekIdsRequiredForConflicts = "Week IDs are required for conflict checking";
        public const string AtLeastOneValidWeekId = "At least one valid week ID is required";
    }
}
