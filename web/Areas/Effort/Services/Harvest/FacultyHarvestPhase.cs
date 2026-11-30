using Microsoft.EntityFrameworkCore;
using Viper.Areas.Effort.Constants;
using Viper.Areas.Effort.Models.DTOs.Responses;

namespace Viper.Areas.Effort.Services.Harvest;

/// <summary>
/// Phase 4: adds active senate, federation, and teaching faculty from PPS who have no effort
/// in the earlier phases, so they can verify "no effort" for the term.
/// Runs last because it only adds people the other phases did not find.
/// </summary>
public sealed class FacultyHarvestPhase : HarvestPhaseBase
{
    /// <inheritdoc />
    public override string PhaseName => EffortConstants.PhaseFaculty;

    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    public override async Task GeneratePreviewAsync(HarvestContext context, CancellationToken ct = default)
    {
        var alreadyFound = context.Preview.CrestInstructors
            .Concat(context.Preview.NonCrestInstructors)
            .Concat(context.Preview.ClinicalInstructors)
            .Select(i => i.MothraId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var faculty = await GetPpsFacultyPreviewsAsync(context, ct);
        context.Preview.FacultyInstructors.AddRange(faculty.Where(f => !alreadyFound.Contains(f.MothraId)));

        // All of them: earlier phases need a VIPER person too, and Clinical lists AAUD faculty
        // without checking, so its import would skip them
        var notFound = context.PpsFacultyNotFound.Select(f => f.FullName).ToList();

        context.Preview.FacultyInstructors.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));

        // PPS only has today's jobs, so for a term that has ended these people may have been
        // hired after it or held a different title then
        var termEnd = await context.ViperContext.Terms
            .AsNoTracking()
            .Where(t => t.TermCode == context.TermCode)
            .Select(t => (DateTime?)t.EndDate)
            .FirstOrDefaultAsync(ct);
        var fromPps = context.Preview.FacultyInstructors.Count + context.ClinicalPpsOnlyMothraIds.Count;
        if (fromPps > 0 && termEnd < DateTime.Today)
        {
            var warning = new HarvestWarning
            {
                Phase = PhaseName,
                Message = "This term has ended: faculty added from current PPS jobs (in Other Faculty, and Clinical "
                    + "faculty with no AAUD record) may have had a different job or none during it"
            };
            context.Warnings.Add(warning);
            context.Preview.Warnings.Add(warning);
        }

        if (notFound.Count > 0)
        {
            var warning = new HarvestWarning
            {
                Phase = PhaseName,
                Message = $"{notFound.Count} faculty not added: no AAUD MothraId or no VIPER person record",
                Details = string.Join("; ", notFound.Order())
            };
            context.Warnings.Add(warning);
            context.Preview.Warnings.Add(warning);
        }
    }

    /// <inheritdoc />
    public override async Task ExecuteAsync(HarvestContext context, CancellationToken ct = default)
    {
        context.Logger.LogInformation(
            "Importing {Count} faculty with no effort for term {TermCode}",
            context.Preview.FacultyInstructors.Count,
            context.TermCode);

        foreach (var instructor in context.Preview.FacultyInstructors)
        {
            await ImportPersonAsync(instructor, context, ct);
        }
    }
}
