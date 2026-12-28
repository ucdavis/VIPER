using Microsoft.EntityFrameworkCore;
using Viper.Models.ClinicalScheduler;

namespace Viper.Classes.SQLContext;

public class ClinicalSchedulerContext : DbContext
{
    public ClinicalSchedulerContext(DbContextOptions<ClinicalSchedulerContext> options) : base(options)
    {
    }

    // Clinical Scheduler models - map directly to Clinical Scheduler database tables
    public virtual DbSet<Rotation> Rotations { get; set; }
    public virtual DbSet<Service> Services { get; set; }
    public virtual DbSet<InstructorSchedule> InstructorSchedules { get; set; }
    public virtual DbSet<Week> Weeks { get; set; }
    public virtual DbSet<WeekGradYear> WeekGradYears { get; set; }
    public virtual DbSet<Person> Persons { get; set; }
    public virtual DbSet<Status> Statuses { get; set; }
    public virtual DbSet<ScheduleAudit> ScheduleAudits { get; set; }
    public virtual DbSet<RequestAudit> RequestAudits { get; set; }
    public virtual DbSet<Didactic> Didactics { get; set; }
    public virtual DbSet<AdminAudit> AdminAudits { get; set; }
    public virtual DbSet<ExternalRequestAudit> ExternalRequestAudits { get; set; }
    public virtual DbSet<VWeek> VWeeks { get; set; }
    public virtual DbSet<RotationWeeklyPref> RotationWeeklyPrefs { get; set; }
    public virtual DbSet<ServiceChief> ServiceChiefs { get; set; }
    public virtual DbSet<ServiceRequest> ServiceRequests { get; set; }
    public virtual DbSet<ClinicalEmphasis> ClinicalEmphases { get; set; }
    public virtual DbSet<PrimaryEmphasisLink> PrimaryEmphasisLinks { get; set; }
    public virtual DbSet<PrimaryEmphasis> PrimaryEmphases { get; set; }
    public virtual DbSet<StudentDidactic> StudentDidactics { get; set; }
    public virtual DbSet<CoreService> CoreServices { get; set; }
    public virtual DbSet<ServiceCoreService> ServiceCoreServices { get; set; }
    public virtual DbSet<StudentCoreService> StudentCoreServices { get; set; }
    public virtual DbSet<ExternalEmailTemplate> ExternalEmailTemplates { get; set; }
    public virtual DbSet<Visitor> Visitors { get; set; }
    public virtual DbSet<ExternalStudent> ExternalStudents { get; set; }
    public virtual DbSet<StudentScheduleEntry> StudentSchedules { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Rotation>(entity =>
        {
            entity.HasKey(e => e.RotId);
            entity.ToTable("Rotation", schema: "dbo");

            entity.Property(e => e.RotId).HasColumnName("Rot_ID");
            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.Name).HasColumnName("Rot_Name");
            entity.Property(e => e.Abbreviation).HasColumnName("Rot_Abbrev");
            entity.Property(e => e.SubjectCode).HasColumnName("SubjCode").IsRequired(false);
            entity.Property(e => e.CourseNumber).HasColumnName("CrseNumb").IsRequired(false);
            entity.Property(e => e.Assignable).HasColumnName("Assignable");
            // No HasDefaultValue(true): EF would then leave true out of an insert, and the column's own default is 0
            entity.Property(e => e.Active).HasColumnName("active");

            entity.HasOne(e => e.Service).WithMany(s => s.Rotations)
               .HasForeignKey(e => e.ServiceId);
        });

        modelBuilder.Entity<Service>(entity =>
        {
            entity.HasKey(e => e.ServiceId);
            entity.ToTable("Service", schema: "dbo");

            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.ServiceName).HasColumnName("ServiceName");
            entity.Property(e => e.ShortName).HasColumnName("ShortName");
            entity.Property(e => e.ScheduleEditPermission).HasColumnName("ScheduleEditPermission").IsRequired(false);
            entity.Property(e => e.MinConsecutiveWeeks).HasColumnName("MinConsecutiveWeeks").IsRequired(false);
            entity.Property(e => e.Active).HasColumnName("Active").IsRequired(false);
            entity.Property(e => e.MinStudents).HasColumnName("MinStudents");
            entity.Property(e => e.MaxStudents).HasColumnName("MaxStudents");
            entity.Property(e => e.CereCode).HasColumnName("CERE_CODE").HasMaxLength(25);
            entity.Property(e => e.VmacsService).HasColumnName("VMACS_SERVICE").HasMaxLength(50);
            entity.Property(e => e.SAService).HasColumnName("SA_Service");
            entity.Property(e => e.LAService).HasColumnName("LA_Service");
            entity.Property(e => e.CanvasCourseId).HasColumnName("CanvasCourseID");
            entity.Property(e => e.LastModified).HasColumnName("LastMod");
            entity.Property(e => e.ModifiedBy).HasColumnName("ModBy").HasMaxLength(8);
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Equipment).HasColumnType("text");
        });

        modelBuilder.Entity<ClinicalEmphasis>(entity =>
        {
            entity.HasKey(e => e.ClinicalEmphasisId);
            entity.ToTable("ClinicalEmphasis", schema: "dbo");
            entity.Property(e => e.ClinicalEmphasisId).HasColumnName("ClinicalEmphasis_ID");
            entity.Property(e => e.Name).HasColumnName("ClinicalEmphasisName").HasMaxLength(50);
        });

        modelBuilder.Entity<PrimaryEmphasis>(entity =>
        {
            entity.HasKey(e => e.PrimaryEmphasisId);
            entity.ToTable("PrimaryEmphasis", schema: "dbo");
            entity.Property(e => e.PrimaryEmphasisId).HasColumnName("Primary_ID");
            entity.Property(e => e.Name).HasColumnName("Emphasis_Name").HasMaxLength(50);
            entity.Property(e => e.EmphasisType).HasColumnName("Emphasis_Type").HasMaxLength(2);
            entity.Property(e => e.Abbreviation).HasColumnName("Emphasis_Abbrev").HasMaxLength(3);
        });

        modelBuilder.Entity<StudentDidactic>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("StudentDidactic", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("StudentDidactic_ID");
            entity.Property(e => e.DidacticId).HasColumnName("Didactic_ID");
        });

        modelBuilder.Entity<PrimaryEmphasisLink>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("link_PrimEmphasis_ClinEmphasis", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("PrimClinEmphasis_ID");
            entity.Property(e => e.ClinicalEmphasisId).HasColumnName("ClinicalEmphasis_ID");
        });

        modelBuilder.Entity<CoreService>(entity =>
        {
            entity.HasKey(e => e.CoreId);
            entity.ToTable("CoreService", schema: "dbo");
            entity.Property(e => e.CoreId).HasColumnName("Core_ID");
            entity.Property(e => e.CoreName).HasMaxLength(50);
            entity.Property(e => e.EmphasisId).HasColumnName("Emphasis_ID");
        });

        modelBuilder.Entity<ServiceCoreService>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("link_Service_CoreService", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("ServiceCoreService_ID");
            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
            entity.Property(e => e.CoreId).HasColumnName("Core_ID");
            entity.Property(e => e.EmphasisId).HasColumnName("Emphasis_ID");
            entity.HasOne(e => e.Service).WithMany().HasForeignKey(e => e.ServiceId);
            entity.HasOne(e => e.CoreService).WithMany(c => c.ServiceLinks).HasForeignKey(e => e.CoreId);
        });

        modelBuilder.Entity<StudentCoreService>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("StudentCoreServices", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("StuCore_ID");
            entity.Property(e => e.CoreId).HasColumnName("Core_ID");
        });

        modelBuilder.Entity<ExternalEmailTemplate>(entity =>
        {
            entity.HasKey(e => e.TemplateId);
            entity.ToTable("ExternalEmailTemplate", schema: "dbo");
            entity.Property(e => e.TemplateId).HasColumnName("templateId");
            entity.Property(e => e.Label).HasColumnName("label").HasMaxLength(50);
            entity.Property(e => e.Text).HasColumnName("text");
            entity.Property(e => e.FromEmail).HasColumnName("fromEmail").HasMaxLength(250);
            entity.Property(e => e.FromName).HasColumnName("fromName").HasMaxLength(250);
            // Tokens, so a save or delete fails if another request just changed which templates scheduled emails use
            entity.Property(e => e.IsDefault).HasColumnName("default").IsConcurrencyToken();
            entity.Property(e => e.ExternshipLetter).HasColumnName("externshipLetter").IsConcurrencyToken();
            entity.Property(e => e.Html).HasColumnName("html");
            entity.Property(e => e.Modified).HasColumnName("modified");
            entity.Property(e => e.ModifiedBy).HasColumnName("modifiedby").HasMaxLength(8);
        });

        modelBuilder.Entity<Visitor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("visitor", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.MothraId).HasColumnName("mothraid").HasMaxLength(8);
            entity.Property(e => e.StartWeekId).HasColumnName("startWeekID");
            entity.Property(e => e.EndWeekId).HasColumnName("endWeekID");
            entity.Property(e => e.AddUser).HasColumnName("addUser").HasMaxLength(8);
            entity.Property(e => e.AddDate).HasColumnName("addDate");
            entity.Property(e => e.ModifyUser).HasColumnName("modifyUser").HasMaxLength(8);
            entity.Property(e => e.ModifyDate).HasColumnName("modifyDate");
        });

        modelBuilder.Entity<ExternalStudent>(entity =>
        {
            entity.HasKey(e => e.ExternalStudentId);
            entity.ToTable("ExternalStudent", schema: "dbo");
            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.Email).HasMaxLength(500);
            // The column is numeric(18,0)
            entity.Property(e => e.GradYear).HasColumnType("numeric(18,0)").HasConversion<decimal>();
            // A token, so one student cannot be promoted to two accounts at once
            entity.Property(e => e.MothraId).HasMaxLength(8).IsConcurrencyToken();
        });

        modelBuilder.Entity<StudentScheduleEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("studentSchedule", schema: "dbo");
            entity.Property(e => e.Id).HasColumnName("studentSchedule_ID");
            entity.Property(e => e.MothraId).HasColumnName("Mothra_ID").HasMaxLength(8);
            entity.Property(e => e.ExternalStudentId).HasColumnName("externalStudentId");
        });

        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);
            entity.ToTable("ServiceRequest", schema: "dbo");
            entity.Property(e => e.RequestId).HasColumnName("Request_ID");
            entity.Property(e => e.ServiceId).HasColumnName("Service_ID");
        });

        modelBuilder.Entity<ServiceChief>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("ServiceChief", schema: "dbo");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.MothraId).HasColumnName("MothraID");
            entity.Property(e => e.ServiceId).HasColumnName("serviceID");
        });

        modelBuilder.Entity<InstructorSchedule>(entity =>
        {
            entity.HasKey(e => e.InstructorScheduleId);
            entity.ToTable("InstructorSchedule", schema: "dbo");

            entity.Property(e => e.InstructorScheduleId).HasColumnName("InstructorSchedule_ID");
            entity.Property(e => e.MothraId).HasColumnName("Mothra_ID");
            entity.Property(e => e.RotationId).HasColumnName("Rot_ID");
            entity.Property(e => e.WeekId).HasColumnName("Week_ID");
            entity.Property(e => e.Evaluator).HasColumnName("evaluator");
            entity.Property(e => e.Role).HasColumnName("role").IsRequired(false);
            entity.Property(e => e.ModifiedBy).HasColumnName("Modified_by").IsRequired(false);
            entity.Property(e => e.ModifiedDate).HasColumnName("Modified_date").IsRequired(false);

            entity.HasOne(e => e.Rotation).WithMany(r => r.InstructorSchedules)
               .HasForeignKey(e => e.RotationId);
            entity.HasOne(e => e.Week).WithMany(w => w.InstructorSchedules)
               .HasForeignKey(e => e.WeekId);
            // Person relationship uses MothraId as foreign key and IdsMothraId as principal key
            entity.HasOne(e => e.Person).WithMany()
               .HasForeignKey(e => e.MothraId)
               .HasPrincipalKey(p => p.IdsMothraId);

        });

        modelBuilder.Entity<Week>(entity =>
        {
            entity.HasKey(e => e.WeekId);
            entity.ToTable("Week", schema: "dbo");

            entity.Property(e => e.WeekId).HasColumnName("Week_ID");
            entity.Property(e => e.DateStart).HasColumnName("DateStart");
            entity.Property(e => e.DateEnd).HasColumnName("DateEnd");
            entity.Property(e => e.TermCode).HasColumnName("TermCode");
            entity.Property(e => e.ExtendedRotation).HasColumnName("ExtendedRotation");
            entity.Property(e => e.StartWeek).HasColumnName("StartWeek");
            entity.Property(e => e.ForcedVacation).HasColumnName("ForcedVacation");
        });

        modelBuilder.Entity<Didactic>(entity =>
        {
            entity.HasKey(e => e.DidacticId);
            entity.ToTable("Didactic", schema: "dbo");
            entity.Property(e => e.DidacticId).HasColumnName("Didactic_ID");
            entity.Property(e => e.Name).HasColumnName("Didactic_Name").HasMaxLength(100);
            entity.Property(e => e.StartWeekId).HasColumnName("StartWeek_ID");
            entity.Property(e => e.EndWeekId).HasColumnName("EndWeek_ID");
            entity.Property(e => e.GradYear).HasColumnName("GradYear");
            entity.Property(e => e.CourseNum).HasColumnName("CourseNum").HasMaxLength(4);
            entity.Property(e => e.NumWeeks).HasColumnName("NumWeeks");
            entity.Property(e => e.DidacticType).HasColumnName("Didactic_Type").HasMaxLength(10);
            entity.Property(e => e.Requires).HasColumnName("Requires").HasMaxLength(2);
            entity.Property(e => e.RequiresPrimaryEmphasis).HasColumnName("RequiresPrimaryEmphasis").HasMaxLength(3);
            entity.Property(e => e.ForcesClinicalEmphasisId).HasColumnName("ForcesClinicalEmphasis_ID");
            entity.Property(e => e.Active).HasColumnName("active");
        });

        modelBuilder.Entity<WeekGradYear>(entity =>
        {
            entity.HasKey(e => e.WeekGradYearId);
            entity.ToTable("weekGradYear", schema: "dbo");
            entity.Property(e => e.WeekGradYearId).HasColumnName("Weekgradyear_ID");
            entity.Property(e => e.WeekId).HasColumnName("Week_ID");
            entity.HasOne(e => e.Week).WithMany(w => w.WeekGradYears)
               .HasForeignKey(e => e.WeekId);
        });


        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.IdsMothraId);
            entity.ToTable("vPerson", schema: "dbo"); // Maps to person view for instructor data

            entity.Property(e => e.IdsMothraId).HasColumnName("ids_mothraID");
            entity.Property(e => e.PersonDisplayFullName).HasColumnName("fullName");
            entity.Property(e => e.PersonDisplayLastName).HasColumnName("person_display_last_name");
            entity.Property(e => e.PersonDisplayFirstName).HasColumnName("person_display_first_name");
            entity.Property(e => e.IdsMailId).HasColumnName("ids_mailID").IsRequired(false);
        });


        modelBuilder.Entity<Status>(entity =>
        {
            entity.HasKey(e => e.GradYear);
            entity.ToTable("Status", schema: "dbo"); // Contains grad year configuration and scheduling settings

            entity.Property(e => e.GradYear).HasColumnName("GradYear");
            entity.Property(e => e.OpenDate).HasColumnName("OpenDate");
            entity.Property(e => e.CloseDate).HasColumnName("CloseDate");
            entity.Property(e => e.NumWeeks).HasColumnName("NumWeeks");
            entity.Property(e => e.SAStreamCrn).HasColumnName("SAStreamCRN");
            entity.Property(e => e.LAStreamCrn).HasColumnName("LAStreamCRN");
            entity.Property(e => e.ExtRequestOpen).HasColumnName("ExtRequestOpen");
            entity.Property(e => e.ExtRequestDeadline).HasColumnName("ExtRequestDeadline");
            entity.Property(e => e.ExtRequestReopen).HasColumnName("ExtRequestReopen");
            // Tokens, so two managers moving a default at once cannot leave two defaults
            entity.Property(e => e.DefaultGradYear).HasColumnName("DefaultGradYear").IsConcurrencyToken();
            entity.Property(e => e.DefaultSelectionYear).HasColumnName("DefaultSelectionYear").IsConcurrencyToken();
            entity.Property(e => e.PublishSchedule).HasColumnName("PublishSchedule");
        });

        modelBuilder.Entity<RotationWeeklyPref>(entity =>
        {
            entity.HasKey(e => e.RotationWeeklyPrefsId);
            entity.ToTable("RotationWeeklyPref", schema: "dbo");

            entity.Property(e => e.RotationWeeklyPrefsId).HasColumnName("RotationWeeklyPrefs_ID");
            entity.Property(e => e.RotId).HasColumnName("Rot_ID");
            entity.Property(e => e.WeekId).HasColumnName("Week_ID");
            entity.Property(e => e.MinStudents).HasColumnName("MinStudents");
            entity.Property(e => e.MaxStudents).HasColumnName("MaxStudents");
            entity.Property(e => e.ModifiedBy).HasColumnName("Modified_by").HasMaxLength(8);
            entity.Property(e => e.ModifiedDate).HasColumnName("Modified_Date");
            entity.Property(e => e.Closed).HasColumnName("Closed");
            entity.Property(e => e.Virtual).HasColumnName("Virtual").HasDefaultValue(false);
            entity.Property(e => e.GradeMode).HasColumnName("GradeMode").HasMaxLength(20);
            entity.Property(e => e.GradeModeLevel).HasColumnName("GradeModeLevel").HasMaxLength(20);

            entity.HasOne(e => e.Rotation).WithMany()
                .HasForeignKey(e => e.RotId)
                .HasConstraintName("FK_RotationWeeklyPref_Rotation");

            entity.HasOne(e => e.Week).WithMany()
                .HasForeignKey(e => e.WeekId)
                .HasConstraintName(null);
        });

        modelBuilder.Entity<ScheduleAudit>(entity =>
        {
            entity.HasKey(e => e.ScheduleAuditId);
            entity.ToTable("ScheduleAudit", schema: "dbo");

            entity.Property(e => e.ScheduleAuditId).HasColumnName("ScheduleAudit_ID");
            entity.Property(e => e.ModifiedBy).HasColumnName("modBy");
            entity.Property(e => e.TimeStamp).HasColumnName("timestamp");
            entity.Property(e => e.Action).HasColumnName("action");
            entity.Property(e => e.Area).HasColumnName("area").IsRequired();
            entity.Property(e => e.RotationId).HasColumnName("rot_ID").IsRequired(false);
            entity.Property(e => e.WeekId).HasColumnName("week_ID").IsRequired(false);
            entity.Property(e => e.MothraId).HasColumnName("mothraID").IsRequired(false);


            entity.HasOne(e => e.Rotation).WithMany()
               .HasForeignKey(e => e.RotationId)
               .HasConstraintName(null); // No actual FK constraint in database

            entity.HasOne(e => e.Week).WithMany()
               .HasForeignKey(e => e.WeekId)
               .HasConstraintName(null); // No actual FK constraint in database

            entity.HasOne(e => e.Person).WithMany()
               .HasForeignKey(e => e.MothraId)
               .HasPrincipalKey(p => p.IdsMothraId)
               .HasConstraintName(null); // No actual FK constraint in database
        });

        modelBuilder.Entity<RequestAudit>(entity =>
        {
            entity.HasKey(e => e.RequestAuditId);
            entity.ToTable("RequestAudit", schema: "dbo");
            entity.Property(e => e.RequestAuditId).HasColumnName("RequestAudit_ID");
            entity.Property(e => e.Section).HasColumnName("Section").HasMaxLength(50);
            entity.Property(e => e.Detail).HasColumnName("Detail");
            entity.Property(e => e.StudentMothraId).HasColumnName("StudentMothra_ID").HasMaxLength(8);
            entity.Property(e => e.ModifiedBy).HasColumnName("ModBy").HasMaxLength(8);
            entity.Property(e => e.ModifiedTime).HasColumnName("ModTime");
            entity.Property(e => e.Action).HasColumnName("Action").HasMaxLength(50);
        });

        modelBuilder.Entity<AdminAudit>(entity =>
        {
            entity.HasKey(e => e.AdminAuditId);
            entity.ToTable("AdminAudit", schema: "dbo");
            entity.Property(e => e.AdminAuditId).HasColumnName("AdminAudit_ID");
            entity.Property(e => e.MothraId).HasColumnName("mothraID").HasMaxLength(8);
            entity.Property(e => e.GradYear).HasColumnName("gradYear");
            entity.Property(e => e.RotationId).HasColumnName("rot_ID");
            entity.Property(e => e.WeekId).HasColumnName("week_ID");
            entity.Property(e => e.ServiceId).HasColumnName("service_ID");
            entity.Property(e => e.Area).HasColumnName("area").HasMaxLength(50);
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.Detail).HasColumnName("detail");
            entity.Property(e => e.ModifiedBy).HasColumnName("modBy").HasMaxLength(8);
            entity.Property(e => e.TimeStamp).HasColumnName("timestamp");
        });

        modelBuilder.Entity<ExternalRequestAudit>(entity =>
        {
            entity.HasKey(e => e.ExternalRequestAuditId);
            entity.ToTable("externalRequestAudit", schema: "dbo");
            entity.Property(e => e.ExternalRequestAuditId).HasColumnName("extRequestAuditId");
            entity.Property(e => e.ExternalRequestId).HasColumnName("externalRequestId");
            entity.Property(e => e.ExternshipId).HasColumnName("externshipId");
            entity.Property(e => e.GradYear).HasColumnName("gradYear");
            entity.Property(e => e.StudentMothraId).HasColumnName("studentMothraId").HasMaxLength(8);
            entity.Property(e => e.Area).HasColumnName("area").HasMaxLength(100);
            entity.Property(e => e.Action).HasColumnName("action").HasMaxLength(100);
            entity.Property(e => e.ModifiedBy).HasColumnName("modBy").HasMaxLength(8);
            entity.Property(e => e.TimeStamp).HasColumnName("timestamp");
            entity.Property(e => e.Detail).HasColumnName("detail");
        });

        modelBuilder.Entity<VWeek>(entity =>
        {
            entity.HasKey(e => e.WeekGradYearId);
            entity.ToView("vWeek", schema: "dbo");

            entity.Property(e => e.WeekId).HasColumnName("Week_ID");
            entity.Property(e => e.WeekNum).HasColumnName("weeknum");
            entity.Property(e => e.DateStart).HasColumnName("DateStart");
            entity.Property(e => e.DateEnd).HasColumnName("DateEnd");
            entity.Property(e => e.ExtendedRotation).HasColumnName("ExtendedRotation");
            entity.Property(e => e.TermCode).HasColumnName("TermCode");
            entity.Property(e => e.StartWeek).HasColumnName("StartWeek");
            entity.Property(e => e.ForcedVacation).HasColumnName("ForcedVacation");
            entity.Property(e => e.GradYear).HasColumnName("gradYear");
            entity.Property(e => e.WeekGradYearId).HasColumnName("weekgradyear_id");
        });
    }
}
