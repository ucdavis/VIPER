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
    }
}
