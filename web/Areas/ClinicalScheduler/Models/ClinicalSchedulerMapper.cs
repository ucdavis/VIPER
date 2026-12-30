using Riok.Mapperly.Abstractions;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Requests;
using Viper.Areas.ClinicalScheduler.Models.DTOs.Responses;
using Viper.Models.ClinicalScheduler;

namespace Viper.Areas.ClinicalScheduler.Models
{
    /// <summary>
    /// Compile-time source-generated mapper for the Clinical Scheduler management pages
    /// </summary>
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public static partial class ClinicalSchedulerMapper
    {
        public static partial YearSettingsDto ToYearSettingsDto(Status source);

        // CRNs are trimmed by the service; GradYear is the key and never changes
        [MapperIgnoreTarget(nameof(Status.GradYear))]
        [MapperIgnoreTarget(nameof(Status.SAStreamCrn))]
        [MapperIgnoreTarget(nameof(Status.LAStreamCrn))]
        public static partial void ApplyYearSettings(UpdateYearSettingsRequest source, [MappingTarget] Status target);

        [MapperIgnoreTarget(nameof(ManagedServiceDto.Chiefs))]
        [MapperIgnoreTarget(nameof(ManagedServiceDto.ModifiedByName))]
        public static partial ManagedServiceDto ToManagedServiceDto(Service source);

        // A projection, so the list query does not read the long texts. The service adds the chiefs and the modifier's name
        public static partial IQueryable<ManagedServiceSummaryDto> ProjectToManagedServiceSummaryDto(this IQueryable<Service> source);

        // The service sets the audit columns and trims the names
        [MapperIgnoreTarget(nameof(Service.ServiceId))]
        [MapperIgnoreTarget(nameof(Service.ModifiedBy))]
        [MapperIgnoreTarget(nameof(Service.LastModified))]
        [MapperIgnoreTarget(nameof(Service.Rotations))]
        public static partial void ApplyServiceSettings(SaveServiceRequest source, [MappingTarget] Service target);

        [MapProperty(nameof(Rotation.Service) + "." + nameof(Service.ServiceName), nameof(ManagedRotationDto.ServiceName))]
        [MapProperty(nameof(Rotation.Service) + "." + nameof(Service.Active), nameof(ManagedRotationDto.ServiceActive))]
        public static partial ManagedRotationDto ToManagedRotationDto(Rotation source);

        // The service trims the text
        [MapperIgnoreTarget(nameof(Rotation.RotId))]
        [MapperIgnoreTarget(nameof(Rotation.Service))]
        [MapperIgnoreTarget(nameof(Rotation.InstructorSchedules))]
        public static partial void ApplyRotationSettings(SaveRotationRequest source, [MappingTarget] Rotation target);

        public static partial EmailTemplateDto ToEmailTemplateDto(ExternalEmailTemplate source);

        // The service sets the key, audit columns and trimmed label
        [MapperIgnoreTarget(nameof(ExternalEmailTemplate.TemplateId))]
        [MapperIgnoreTarget(nameof(ExternalEmailTemplate.Modified))]
        [MapperIgnoreTarget(nameof(ExternalEmailTemplate.ModifiedBy))]
        public static partial void ApplyEmailTemplate(SaveEmailTemplateRequest source, [MappingTarget] ExternalEmailTemplate target);

        // The service trims the name and syncs the links
        [MapperIgnoreTarget(nameof(CoreService.CoreId))]
        [MapperIgnoreTarget(nameof(CoreService.ServiceLinks))]
        public static partial void ApplyCoreService(SaveCoreServiceRequest source, [MappingTarget] CoreService target);

        // The service trims the text; the grad year and promoted account do not change here
        [MapperIgnoreTarget(nameof(ExternalStudent.ExternalStudentId))]
        [MapperIgnoreTarget(nameof(ExternalStudent.GradYear))]
        [MapperIgnoreTarget(nameof(ExternalStudent.MothraId))]
        public static partial void ApplyExternalStudent(SaveExternalStudentRequest source, [MappingTarget] ExternalStudent target);

        // The service trims the text; the grad year and active flag do not change here
        [MapperIgnoreTarget(nameof(Didactic.DidacticId))]
        [MapperIgnoreTarget(nameof(Didactic.GradYear))]
        [MapperIgnoreTarget(nameof(Didactic.Active))]
        public static partial void ApplyDidactic(SaveDidacticRequest source, [MappingTarget] Didactic target);

        // Service flag columns are nullable bits, except Externship, which is an int
        private static bool ToBool(bool? value) => value == true;
        private static bool ToBool(int? value) => value > 0;
        private static int? ToInt(bool value) => value ? 1 : 0;
    }
}
