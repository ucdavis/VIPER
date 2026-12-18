using Viper.Classes.Utilities;

namespace Viper.test.Classes.Utilities;

/// <summary>
/// Unit tests for ExcelHelper utility methods.
/// </summary>
public sealed class ExcelHelperTests
{
    #region SanitizeStringCell Tests

    [Fact]
    public void SanitizeStringCell_PrefixesFormulaWithApostrophe()
    {
        Assert.Equal("'=SUM(A1)", ExcelHelper.SanitizeStringCell("=SUM(A1)"));
    }

    [Fact]
    public void SanitizeStringCell_PrefixesPlusSign()
    {
        Assert.Equal("'+cmd", ExcelHelper.SanitizeStringCell("+cmd"));
    }

    [Fact]
    public void SanitizeStringCell_PrefixesMinusSign()
    {
        Assert.Equal("'-calculation", ExcelHelper.SanitizeStringCell("-calculation"));
    }

    [Fact]
    public void SanitizeStringCell_PrefixesAtSign()
    {
        Assert.Equal("'@SUM", ExcelHelper.SanitizeStringCell("@SUM"));
    }

    [Theory]
    [InlineData("\t=SUM(A1)")]
    [InlineData("\r=SUM(A1)")]
    [InlineData("\n+cmd")]
    [InlineData("\r\n-calculation")]
    [InlineData("   @SUM")]
    [InlineData(" \t\r\n=HYPERLINK(\"x\")")]
    public void SanitizeStringCell_PrefixesFormulaBehindLeadingWhitespace(string value)
    {
        Assert.Equal("'" + value, ExcelHelper.SanitizeStringCell(value));
    }

    [Theory]
    [InlineData("  Normal text")]
    [InlineData("\tIndented")]
    [InlineData("\r\nSecond line")]
    [InlineData("   ")]
    [InlineData("Ends with =")]
    public void SanitizeStringCell_LeavesNonFormulaTextUnchanged(string value)
    {
        Assert.Equal(value, ExcelHelper.SanitizeStringCell(value));
    }

    [Fact]
    public void SanitizeStringCell_LeavesNormalTextUnchanged()
    {
        Assert.Equal("Normal text", ExcelHelper.SanitizeStringCell("Normal text"));
    }

    [Fact]
    public void SanitizeStringCell_LeavesEmptyStringUnchanged()
    {
        Assert.Equal("", ExcelHelper.SanitizeStringCell(""));
    }

    [Fact]
    public void SanitizeStringCell_ReturnsEmptyStringForNull()
    {
        Assert.Equal("", ExcelHelper.SanitizeStringCell(null));
    }

    [Fact]
    public void SanitizeStringCell_DoublesALeadingApostrophe()
    {
        // ClosedXML treats a literal leading apostrophe as Excel's "format as text" marker and
        // drops it, so the value's own apostrophe must be doubled to survive.
        Assert.Equal("''Ada", ExcelHelper.SanitizeStringCell("'Ada"));
    }

    [Fact]
    public void SanitizeStringCell_LeavesAnApostropheElsewhereUnchanged()
    {
        Assert.Equal("O'Brien", ExcelHelper.SanitizeStringCell("O'Brien"));
    }

    #endregion

    #region SanitizeSheetName Tests

    [Fact]
    public void SanitizeSheetName_TrimsATrailingApostrophe()
    {
        // ClosedXML rejects a sheet name that begins or ends with an apostrophe.
        Assert.Equal("Students", ExcelHelper.SanitizeSheetName("Students'"));
    }

    [Fact]
    public void SanitizeSheetName_TrimsATrailingApostropheLeftByTruncation()
    {
        string name = new string('A', 30) + "'s Report";
        string sanitized = ExcelHelper.SanitizeSheetName(name);

        Assert.True(sanitized.Length <= 31);
        Assert.False(sanitized.EndsWith('\''));
    }

    [Fact]
    public void SanitizeSheetName_TrimsALeadingApostrophe()
    {
        Assert.Equal("Name", ExcelHelper.SanitizeSheetName("'Name"));
    }

    #endregion

    #region BuildExportFilename Tests

    [Fact]
    public void BuildExportFilename_AllTokens_ProducesCorrectFormat()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "Teaching",
            AcademicYear = "2025-2026",
            Department = "VME"
        });

        Assert.Equal("Teaching-2025-2026-VME.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_OnlyRequired_ProducesMinimalFilename()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "Report"
        });

        Assert.Equal("Report.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_InvalidCharsStripped()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "Test<>Report"
        });

        Assert.Equal("TestReport.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_EmptyReportName_FallsBackToReport()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = ""
        });

        Assert.Equal("Report.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_MultiYearTokens_IncludesYearRange()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "MultiYear",
            StartYear = 2020,
            EndYear = 2025
        });

        Assert.Equal("MultiYear-2020-2025.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_ClinicalType_IncludedInFilename()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "ClinicalEffort",
            AcademicYear = "2024-2025",
            ClinicalType = "VMTH"
        });

        Assert.Equal("ClinicalEffort-2024-2025-VMTH.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_TermName_IncludedInFilename()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "TeachingActivity",
            TermName = "Fall Quarter 2024"
        });

        Assert.Equal("TeachingActivity-Fall Quarter 2024.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_AcademicYearSuppressesTermName()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "EvalSummary",
            AcademicYear = "2022-2023",
            TermName = "2022-2023",
            Department = "VME"
        });

        Assert.Equal("EvalSummary-2022-2023-VME.xlsx", filename);
    }

    [Fact]
    public void BuildExportFilename_InstructorName_IncludedInFilename()
    {
        var filename = ExcelHelper.BuildExportFilename(new ExportFilenameOptions
        {
            ReportName = "MultiYear",
            InstructorName = "Smith, John",
            StartYear = 2020,
            EndYear = 2025
        });

        Assert.Equal("MultiYear-Smith, John-2020-2025.xlsx", filename);
    }

    #endregion
}
