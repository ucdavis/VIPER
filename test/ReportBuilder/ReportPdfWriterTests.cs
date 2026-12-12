using System.Text;
using QuestPDF.Infrastructure;
using Viper.Areas.ReportBuilder.Exporters;
using Viper.Areas.ReportBuilder.Models;

namespace Viper.test.ReportBuilder;

/// <summary>
/// QuestPDF output can't be read back without a PDF parser, so these tests render each layout
/// path (heading variants, both orientations, empty cells, numeric alignment) and check that a
/// PDF comes out. The text in the cells is tested in <see cref="ReportCellFormatterTests"/>.
/// </summary>
public sealed class ReportPdfWriterTests
{
    public ReportPdfWriterTests()
    {
        // Program.cs sets this at startup; unit tests don't run Program.cs.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static ReportExportDocument Document(bool heading, bool landscape)
    {
        return new ReportExportDocument
        {
            Title = "Faculty roster",
            GeneratedAt = new DateTimeOffset(2026, 11, 16, 9, 5, 0, TimeSpan.Zero),
            Filters = heading ? [new ReportAppliedFilter { Label = "Department", Value = "Pathology" }] : [],
            SensitiveNotice = heading ? "Confidential" : null,
            Truncated = heading,
            Landscape = landscape,
            Columns =
            [
                new ReportResultColumn { Name = "Name", Label = "Name", Format = ReportColumnFormat.Text, Sortable = true },
                new ReportResultColumn { Name = "Salary", Label = "Salary", Format = ReportColumnFormat.Currency, Sortable = true },
            ],
            Rows =
            [
                FakeReportQueryExecutor.Row(("Name", "Ada"), ("Salary", 1234.5m)),
                FakeReportQueryExecutor.Row(("Name", null)),
            ],
        };
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void Write_RendersAPdf(bool heading, bool landscape)
    {
        byte[] pdf = ReportPdfWriter.Write(Document(heading, landscape));

        Assert.True(pdf.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [Fact]
    public void NullDocument_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ReportPdfWriter.Write(null!));
    }

    [Fact]
    public void Write_RendersALongFilterSummary()
    {
        // A multi-choice filter can carry up to ReportLimits.MaxChoices (1,000) labels; the
        // summary must be able to run past one page, which only the paginated content (not the
        // repeating header) can do.
        ReportAppliedFilter filter = new()
        {
            Label = "Department",
            Value = string.Join("; ", Enumerable.Range(1, 1_000).Select(i => $"Choice label number {i} is reasonably long")),
        };
        ReportExportDocument document = Document(heading: false, landscape: false) with { Filters = [filter] };

        byte[] pdf = ReportPdfWriter.Write(document);

        Assert.True(pdf.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [Fact]
    public void Write_TitleWithLineBreaks_StillFitsTheRepeatingHeader()
    {
        // The title repeats on every page; QuestPDF requires a page header to fit the same
        // space on every page and fails the whole document's layout if it doesn't. A title at
        // its saved maximum length (ReportDefinitionValidator caps it at 500 characters) made
        // almost entirely of line breaks would, uncollapsed, be hundreds of lines tall.
        ReportExportDocument document = Document(heading: false, landscape: false) with
        {
            Title = string.Join('\n', Enumerable.Repeat("x", 250)),
        };

        byte[] pdf = ReportPdfWriter.Write(document);

        Assert.True(pdf.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [Fact]
    public void Write_NoticeWithLineBreaks_StillFitsTheRepeatingFooter()
    {
        // Same limit and reasoning as the title, for the confidentiality notice that repeats
        // in the footer.
        ReportExportDocument document = Document(heading: false, landscape: false) with
        {
            SensitiveNotice = string.Join('\n', Enumerable.Repeat("x", 250)),
        };

        byte[] pdf = ReportPdfWriter.Write(document);

        Assert.True(pdf.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }

    [Fact]
    public void Write_ColumnLabelWithLineBreaks_StillFitsTheRepeatingHeader()
    {
        // Same limit and reasoning as the title, for a column heading that repeats in the
        // table's header row.
        ReportExportDocument document = Document(heading: false, landscape: false) with
        {
            Columns =
            [
                new ReportResultColumn
                {
                    Name = "Name",
                    Label = string.Join('\n', Enumerable.Repeat("x", 250)),
                    Format = ReportColumnFormat.Text,
                    Sortable = true,
                },
            ],
        };

        byte[] pdf = ReportPdfWriter.Write(document);

        Assert.True(pdf.Length > 0);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));
    }
}
