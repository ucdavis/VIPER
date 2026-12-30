namespace Viper.Areas.ClinicalScheduler.Models.DTOs.Responses
{
    public class ManagedRotationDto
    {
        public int RotId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Abbreviation { get; set; } = string.Empty;
        public string? SubjectCode { get; set; }
        public string? CourseNumber { get; set; }
        public int ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public bool ServiceActive { get; set; }
        public bool Assignable { get; set; }
        public bool Active { get; set; }
    }

    /// <summary>A Banner course a rotation can point to</summary>
    public class RotationCourseDto
    {
        public string SubjectCode { get; set; } = string.Empty;
        public string CourseNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
    }

    /// <summary>A rotation's grade mode for one grad year, as the rotations list shows it</summary>
    public class RotationGradeModesDto
    {
        public int RotId { get; set; }
        /// <summary>Empty when unset (Letter Only by default); more than one when the rotation-level weeks disagree</summary>
        public List<string> GradeModes { get; set; } = [];
        /// <summary>Some blocks override the rotation's grade mode</summary>
        public bool HasOtherWeekModes { get; set; }
    }

    /// <summary>
    /// A rotation's weekly preferences and grade modes for one grad year
    /// </summary>
    public class RotationWeeklyPrefsDto
    {
        public int RotId { get; set; }
        public int GradYear { get; set; }
        /// <summary>The rotation-level grade mode; null when unset or when rotation-level weeks disagree</summary>
        public string? GradeMode { get; set; }
        public ServiceLimitsDto? ServiceLimits { get; set; }
        public List<WeeklyPrefDto> Weeks { get; set; } = [];
    }

    /// <summary>The student limits of a rotation's service, to warn about unusual weekly values</summary>
    public class ServiceLimitsDto
    {
        public int? MinStudents { get; set; }
        public int? MaxStudents { get; set; }
        public int? HardMin { get; set; }
        public int? HardMax { get; set; }
    }

    public class WeeklyPrefDto
    {
        public int RotationWeeklyPrefId { get; set; }
        public int WeekId { get; set; }
        public int WeekNum { get; set; }
        public DateTime DateStart { get; set; }
        public DateTime DateEnd { get; set; }
        /// <summary>First week of a block; its grade mode applies until the next start week</summary>
        public bool StartWeek { get; set; }
        public int MinStudents { get; set; }
        public int MaxStudents { get; set; }
        public bool Closed { get; set; }
        public bool Virtual { get; set; }
        public string? GradeMode { get; set; }
        /// <summary>"week" when this week's block overrides the rotation's grade mode</summary>
        public string? GradeModeLevel { get; set; }
    }
}
