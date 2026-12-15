using Viper.Areas.ReportBuilder.Models;
using Viper.Areas.ReportBuilder.Services;

namespace Viper.test.ReportBuilder;

/// <summary>
/// A report is checked before it's saved or previewed: its source, columns and parameters must
/// exist in the [report] catalog, settings must fit together, and permissions must be RAPS's.
/// </summary>
public sealed class ReportDefinitionValidatorTests
{
    private readonly FakeReportSourceCatalog _catalog = new();
    private readonly FakeReportPermissionLookup _permissions = new();
    private readonly ReportDefinitionValidator _validator;

    public ReportDefinitionValidatorTests()
    {
        _validator = new ReportDefinitionValidator(_catalog, _permissions);
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "FacultyRoster",
            Kind = ReportSourceKind.View,
            Columns =
            [
                FakeReportSourceCatalog.Column("Name"),
                FakeReportSourceCatalog.Column("Dept"),
                FakeReportSourceCatalog.Column("Hired", ReportValueKind.Date),
                FakeReportSourceCatalog.Column("Salary", ReportValueKind.FractionalNumber),
                FakeReportSourceCatalog.Column("Active", ReportValueKind.Boolean),
                new ReportSourceColumn { Name = "Photo", SqlType = "varbinary", Kind = ReportValueKind.Binary, IsNullable = true, IsSupported = false },
            ],
            Parameters = [],
            PagesInSql = true,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "usp_Leave",
            Kind = ReportSourceKind.Procedure,
            Columns = [],
            ColumnsError = "Uses a temp table.",
            Parameters =
            [
                FakeReportSourceCatalog.Parameter("LoginId"),
                // An OUTPUT parameter is never IsSupported (ReportSourceCatalogService.ToParameter);
                // this one also has a SQL default, so it being unmappable doesn't block the source.
                FakeReportSourceCatalog.Parameter("Out", supported: false, hasDefault: true),
                FakeReportSourceCatalog.Parameter("Region", hasDefault: true),
            ],
            PagesInSql = false,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "usp_RequiresUnsupportedArg",
            Kind = ReportSourceKind.Procedure,
            Columns = [FakeReportSourceCatalog.Column("Name")],
            Parameters =
            [
                new ReportSourceParameter { Name = "Payload", SqlType = "varbinary", Kind = ReportValueKind.Binary, IsSupported = false, HasDefault = false },
            ],
            PagesInSql = false,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "DeptChoices",
            Kind = ReportSourceKind.View,
            Columns = [FakeReportSourceCatalog.Column("Value"), FakeReportSourceCatalog.Column("Label")],
            Parameters = [],
            PagesInSql = true,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "UnreadableChoices",
            Kind = ReportSourceKind.View,
            Columns = [],
            ColumnsError = "Could not read columns.",
            Parameters = [],
            PagesInSql = true,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "usp_Duplicate",
            Kind = ReportSourceKind.Procedure,
            Columns = [FakeReportSourceCatalog.Column("Name"), FakeReportSourceCatalog.Column("Name")],
            Parameters = [],
            PagesInSql = false,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "XmlLabelChoices",
            Kind = ReportSourceKind.View,
            Columns =
            [
                FakeReportSourceCatalog.Column("Value"),
                new ReportSourceColumn { Name = "Label", SqlType = "xml", Kind = ReportValueKind.Text, IsNullable = true, IsSupported = true },
            ],
            Parameters = [],
            PagesInSql = true,
        });
        _catalog.Sources.Add(new ReportSourceDetail
        {
            Name = "usp_XmlResult",
            Kind = ReportSourceKind.Procedure,
            Columns =
            [
                FakeReportSourceCatalog.Column("Name"),
                new ReportSourceColumn { Name = "Notes", SqlType = "xml", Kind = ReportValueKind.Text, IsNullable = true, IsSupported = true },
            ],
            Parameters = [],
            PagesInSql = false,
        });
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ReportColumnEdit Column(string name, bool visible = true)
    {
        return new ReportColumnEdit { SourceColumn = name, Format = ReportColumnFormat.Text, Sortable = true, Visible = visible };
    }

    private static ReportParameterEdit Parameter(string name, ReportParameterType type = ReportParameterType.Text,
        ReportFilterOperator? op = null, string? defaultValue = null)
    {
        return new ReportParameterEdit { Name = name, Type = type, Operator = op, DefaultValue = defaultValue, Binding = ReportParameterBinding.UserInput };
    }

    private static ReportEditRequest Roster(params ReportParameterEdit[] parameters)
    {
        return new ReportEditRequest
        {
            Title = "Faculty roster",
            Source = "facultyroster",
            Columns = [Column("name"), Column("Dept")],
            Parameters = parameters,
            Permissions = ["svmsecure.personnel", " SVMSecure.Personnel "],
        };
    }

    private Task<ReportValidation> Validate(ReportEditRequest request)
    {
        return _validator.ValidateAsync(request, Ct);
    }

    [Fact]
    public async Task ValidReport_HasNoErrorsAndTheCatalogsSpellings()
    {
        ReportValidation result = await Validate(Roster());

        Assert.Empty(result.Errors);
        Assert.Equal("FacultyRoster", result.Source?.Name);
        Assert.Equal("Name", result.SourceNames["name"]);
        Assert.Equal(["SVMSecure.Personnel"], result.Permissions);
    }

    [Fact]
    public async Task ReportFields_AreChecked()
    {
        ReportValidation result = await Validate(Roster() with
        {
            Title = " ",
            Area = new string('a', 501),
            SensitiveNotice = new string('n', 501),
            PageSize = 0,
        });

        Assert.Equal(
            [
                "Enter a title.",
                "The area must be 500 characters or fewer.",
                "The confidentiality notice must be 500 characters or fewer.",
                "Rows per page must be between 1 and 500.",
            ],
            result.Errors);
    }

    [Theory]
    [InlineData("", "Choose a data source.")]
    [InlineData("Dropped", "'Dropped' isn't a view or procedure in the [report] schema.")]
    public async Task UnknownSource_IsAnErrorAndNothingElseIsChecked(string source, string error)
    {
        ReportValidation result = await Validate(Roster() with { Source = source, Columns = [] });

        Assert.Equal([error], result.Errors);
        Assert.Null(result.Source);
    }

    [Fact]
    public async Task Columns_MustExistBeShowableAndListedOnce()
    {
        ReportValidation result = await Validate(Roster() with
        {
            Columns = [Column("Name"), Column("NAME"), Column("Salary2"), Column("Photo"), Column(" ")],
            OrderBy = "Nope",
        });

        Assert.Equal(
            [
                "The column 'NAME' is listed more than once.",
                "The source has no column named 'Salary2'.",
                "The column 'Photo' holds varbinary values, which a report can't show.",
                "Every column needs a source column.",
                "The source has no column named 'Nope' to sort by.",
            ],
            result.Errors);
    }

    [Fact]
    public async Task Columns_AmbiguousWhenTheProcedureRepeatsAColumnName()
    {
        // usp_Duplicate's result set has two columns named "Name" (a procedure can do this;
        // grouping instead of ToDictionary in CheckColumns keeps this from crashing outright).
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Duplicate",
            Source = "usp_Duplicate",
            Columns = [Column("Name")],
        });

        Assert.Equal(["The source has more than one column named 'Name'; it can't be used."], result.Errors);
    }

    [Fact]
    public async Task Columns_AtLeastOneMustShow()
    {
        ReportValidation result = await Validate(Roster() with { Columns = [Column("Name", visible: false)] });

        Assert.Equal(["Show at least one column."], result.Errors);
    }

    [Fact]
    public async Task ColumnHeadings_HaveALimit()
    {
        ReportValidation result = await Validate(Roster() with { Columns = [Column("Name") with { Label = new string('x', 501) }] });

        Assert.Equal(["The heading of 'Name' must be 500 characters or fewer."], result.Errors);
    }

    [Fact]
    public async Task ProcedureWithUnknownColumns_TakesItsColumnsOnTrust()
    {
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Leave",
            Source = "usp_Leave",
            Columns = [Column("Anything")],
            OrderBy = "Anything",
            Parameters = [Parameter("LoginId") with { Binding = ReportParameterBinding.CurrentUserLoginId }],
        });

        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task ProcedureParameters_MustBeOnesItTakes()
    {
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Leave",
            Source = "usp_Leave",
            Columns = [Column("Name")],
            Parameters = [Parameter("Out"), Parameter("Year")],
        });

        Assert.Equal(
            [
                "The parameter 'Out' doesn't match a parameter the procedure takes.",
                "The parameter 'Year' doesn't match a parameter the procedure takes.",
                "The procedure's required parameter 'LoginId' isn't mapped.",
            ],
            result.Errors);
    }

    [Fact]
    public async Task ProcedureParameter_WithNoSqlDefault_MustBeMapped()
    {
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Leave",
            Source = "usp_Leave",
            Columns = [Column("Name")],
            Parameters = [],
        });

        // Region has a SQL default and LoginId is mapped, so neither is reported, only Out/Year's
        // mismatches would be, and this request has none of those either.
        Assert.Equal(["The procedure's required parameter 'LoginId' isn't mapped."], result.Errors);
    }

    [Fact]
    public async Task ProcedureParameter_RequiredButUnsupported_RejectsTheSourceOutright()
    {
        // @Payload varbinary(10) has no default and can't be mapped at all (its type isn't one a
        // report can supply), so EXEC would always omit it and every run would fail: this can't
        // be fixed by mapping something, unlike an ordinary unmapped required parameter.
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Unsupported",
            Source = "usp_RequiresUnsupportedArg",
            Columns = [Column("Name")],
            Parameters = [],
        });

        Assert.Equal(
            ["The procedure's required parameter 'Payload' holds varbinary values, which a report can't supply; this procedure can't be used."],
            result.Errors);
    }

    [Fact]
    public async Task ViewParameters_MustBeColumnsAndListedOnce()
    {
        ReportValidation result = await Validate(Roster(Parameter("Building"), Parameter("Dept"), Parameter("dept"), Parameter(" ")));

        Assert.Equal(
            [
                "The parameter 'Building' doesn't match a column of the view.",
                "The parameter 'dept' is listed more than once.",
                "Every parameter needs a name.",
            ],
            result.Errors);
    }

    [Theory]
    [InlineData(ReportParameterType.MultiChoice, ReportFilterOperator.In, true)]
    [InlineData(ReportParameterType.MultiChoice, ReportFilterOperator.Equals, false)]
    [InlineData(ReportParameterType.Choice, ReportFilterOperator.In, false)]
    [InlineData(ReportParameterType.Text, ReportFilterOperator.Contains, true)]
    [InlineData(ReportParameterType.Number, ReportFilterOperator.Contains, false)]
    [InlineData(ReportParameterType.Date, ReportFilterOperator.From, true)]
    [InlineData(ReportParameterType.Number, ReportFilterOperator.To, true)]
    [InlineData(ReportParameterType.Text, ReportFilterOperator.From, false)]
    [InlineData(ReportParameterType.Boolean, ReportFilterOperator.Equals, true)]
    public async Task Operators_MustSuitTheType(ReportParameterType type, ReportFilterOperator op, bool fits)
    {
        // Each type's own matching column, so this only exercises the operator/type check, not
        // the separate column-type check (CheckColumnType_RejectsAMismatchedFilterType below).
        string column = type switch
        {
            ReportParameterType.Number => "Salary",
            ReportParameterType.Date => "Hired",
            ReportParameterType.Boolean => "Active",
            _ => "Dept",
        };
        ReportParameterEdit parameter = Parameter(column, type, op) with { ChoicesList = [new ReportChoice { Value = "VME", Label = "Medicine" }] };

        ReportValidation result = await Validate(Roster(parameter));

        Assert.Equal(fits, result.Errors.Count == 0);
    }

    [Theory]
    [InlineData("Dept", ReportParameterType.Number, false)]
    [InlineData("Dept", ReportParameterType.Date, false)]
    [InlineData("Dept", ReportParameterType.Boolean, false)]
    [InlineData("Dept", ReportParameterType.Text, true)]
    [InlineData("Salary", ReportParameterType.Number, true)]
    [InlineData("Salary", ReportParameterType.Text, false)]
    [InlineData("Hired", ReportParameterType.Date, true)]
    [InlineData("Active", ReportParameterType.Boolean, true)]
    public async Task CheckColumnType_RejectsAMismatchedFilterType(string column, ReportParameterType type, bool fits)
    {
        ReportFilterOperator? op = type switch
        {
            ReportParameterType.Number or ReportParameterType.Date => ReportFilterOperator.Equals,
            _ => null,
        };

        ReportValidation result = await Validate(Roster(Parameter(column, type, op)));

        Assert.Equal(fits, result.Errors.Count == 0);
    }

    [Fact]
    public async Task OrderBy_OnAViewRejectsAnUnorderableColumn()
    {
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Xml",
            Source = "XmlLabelChoices",
            Columns = [Column("Value")],
            OrderBy = "Label",
        });

        Assert.Equal(["The column 'Label' holds xml values, which can't be sorted by."], result.Errors);
    }

    [Fact]
    public async Task OrderBy_OnAProcedureAllowsAnUnorderableColumn()
    {
        // A procedure sorts its buffered result in memory (ReportRunService.IsOrderableColumn),
        // so the view-only SQL ORDER BY restriction doesn't apply to one.
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Xml",
            Source = "usp_XmlResult",
            Columns = [Column("Name")],
            OrderBy = "Notes",
        });

        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task CheckColumnType_RejectsAContainsFilterOnAnXmlColumn()
    {
        // Contains emits LIKE (ReportSqlBuilder), which SQL Server also rejects on xml.
        ReportValidation result = await Validate(new ReportEditRequest
        {
            Title = "Xml",
            Source = "XmlLabelChoices",
            Columns = [Column("Value")],
            Parameters = [Parameter("Label", ReportParameterType.Text, ReportFilterOperator.Contains)],
        });

        Assert.Equal(["The parameter 'Label' is a Text filter, but its column holds Text values."], result.Errors);
    }

    [Fact]
    public async Task CheckColumnType_AllowsAContainsFilterOnANumericColumn()
    {
        // LIKE converts a non-text column to text, so unlike Equals, Contains isn't limited to
        // searchable text columns - only xml (and the other non-searchable text kinds) are rejected.
        ReportValidation result = await Validate(Roster(Parameter("Salary", ReportParameterType.Text, ReportFilterOperator.Contains)));

        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task MultiChoiceWithoutAnOperator_NeedsIn()
    {
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.MultiChoice) with
        {
            ChoicesSource = "DeptChoices",
        }));

        Assert.Equal(["The parameter 'Dept' can't use 'Equals' with a MultiChoice value."], result.Errors);
    }

    [Fact]
    public async Task Choices_NeedAListOrACatalogView()
    {
        ReportValidation result = await Validate(Roster(
            Parameter("Name", ReportParameterType.Choice),
            Parameter("Dept", ReportParameterType.Choice) with { ChoicesSource = "usp_Leave" },
            Parameter("Hired", ReportParameterType.Choice) with { ChoicesSource = " deptchoices " }));

        Assert.Equal(
            [
                "The parameter 'Name' needs a list of choices or a view to read them from.",
                "The parameter 'Dept''s choices view 'usp_Leave' isn't a view in the [report] schema.",
            ],
            result.Errors);
    }

    [Fact]
    public async Task ChoicesView_NeedsValueAndLabelColumns()
    {
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with
        {
            ChoicesSource = "FacultyRoster",
        }));

        Assert.Equal(["The parameter 'Dept''s choices view 'FacultyRoster' needs a 'Value' and a 'Label' column."], result.Errors);
    }

    [Fact]
    public async Task ChoicesView_WithUnreadableColumns_IsRejected()
    {
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with
        {
            ChoicesSource = "UnreadableChoices",
        }));

        Assert.Equal(["The parameter 'Dept''s choices view 'UnreadableChoices' needs a 'Value' and a 'Label' column."], result.Errors);
    }

    [Fact]
    public async Task ChoicesView_WithAnUnorderableLabelColumn_IsRejected()
    {
        // BuildChoices always sorts by Label; SQL Server rejects ORDER BY on an xml column, so a
        // saved report using this view could never load its choices.
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with
        {
            ChoicesSource = "XmlLabelChoices",
        }));

        Assert.Equal(["The parameter 'Dept''s choices view 'XmlLabelChoices' needs a 'Value' and a 'Label' column."], result.Errors);
    }

    [Fact]
    public async Task ChoicesView_GoneBeforeItsColumnsAreRead_IsRejected()
    {
        _catalog.VanishedAfterListing.Add("DeptChoices");

        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with
        {
            ChoicesSource = "DeptChoices",
        }));

        Assert.Equal(["The parameter 'Dept''s choices view 'DeptChoices' needs a 'Value' and a 'Label' column."], result.Errors);
    }

    [Fact]
    public async Task ChoiceLists_NeedDistinctValues()
    {
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with
        {
            ChoicesList = [new ReportChoice { Value = "VME", Label = "A" }, new ReportChoice { Value = "vme", Label = "B" }, new ReportChoice { Value = " ", Label = "C" }],
        }));

        Assert.Equal(
            ["The parameter 'Dept' has a choice without a value.", "The parameter 'Dept' has the same choice more than once."],
            result.Errors);
    }

    [Fact]
    public async Task ChoiceLists_CannotExceedTheMax()
    {
        ReportChoice[] choices = [.. Enumerable.Range(0, ReportLimits.MaxChoices + 1).Select(i => new ReportChoice { Value = $"{i}", Label = $"{i}" })];

        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice) with { ChoicesList = choices }));

        Assert.Equal([$"The parameter 'Dept' can have at most {ReportLimits.MaxChoices} choices."], result.Errors);
    }

    // Each row names a column whose kind actually fits the type under test (Dept, a text column,
    // fits Choice and Text by definition), so this is only ever checking the default against its
    // declared type, not incidentally tripping CheckColumnType's own column-kind mismatch.
    [Theory]
    [InlineData(ReportParameterType.Number, "Salary", "1,000.5", true)]
    [InlineData(ReportParameterType.Number, "Salary", "ten", false)]
    [InlineData(ReportParameterType.Date, "Hired", "2026-03-01", true)]
    [InlineData(ReportParameterType.Date, "Hired", "03/01/2026", false)]
    [InlineData(ReportParameterType.Boolean, "Active", "true", true)]
    [InlineData(ReportParameterType.Boolean, "Active", "yes", false)]
    [InlineData(ReportParameterType.Choice, "Dept", "vme", true)]
    [InlineData(ReportParameterType.Choice, "Dept", "XYZ", false)]
    [InlineData(ReportParameterType.Text, "Dept", "anything", true)]
    public async Task Defaults_MustFitTheType(ReportParameterType type, string column, string value, bool valid)
    {
        ReportFilterOperator? op = type is ReportParameterType.Number or ReportParameterType.Date ? ReportFilterOperator.From : null;
        ReportParameterEdit parameter = Parameter(column, type, op, value) with { ChoicesList = [new ReportChoice { Value = "VME", Label = "Medicine" }] };

        string[] expected = valid ? [] : [$"The parameter '{column}''s default '{value}' isn't a valid {type} value."];

        ReportValidation result = await Validate(Roster(parameter));

        Assert.Equal(expected, result.Errors);
    }

    [Fact]
    public async Task DefaultForAChoiceFromAView_IsCheckedWhenRun()
    {
        ReportValidation result = await Validate(Roster(Parameter("Dept", ReportParameterType.Choice, defaultValue: "Anything") with { ChoicesSource = "DeptChoices" }));

        Assert.Empty(result.Errors);
    }

    [Fact]
    public async Task CurrentUserParameters_SkipTypeChoiceAndDefaultChecks()
    {
        ReportValidation result = await Validate(Roster(Parameter("Name", ReportParameterType.MultiChoice, ReportFilterOperator.Equals, "x") with
        {
            Binding = ReportParameterBinding.CurrentUserLoginId,
        }));

        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData(ReportFilterOperator.Contains)]
    [InlineData(ReportFilterOperator.From)]
    [InlineData(ReportFilterOperator.To)]
    [InlineData(ReportFilterOperator.In)]
    public async Task CurrentUserParameters_OnAView_MustUseEquals(ReportFilterOperator op)
    {
        ReportValidation result = await Validate(Roster(Parameter("Name", ReportParameterType.Text, op) with
        {
            Binding = ReportParameterBinding.CurrentUserLoginId,
        }));

        Assert.Equal(["The parameter 'Name' is filled in automatically and must use 'Equals'."], result.Errors);
    }

    [Fact]
    public async Task ParameterText_HasLimits()
    {
        ReportValidation result = await Validate(Roster(Parameter("Name") with { Label = new string('l', 501), DefaultValue = new string('d', 501) }));

        Assert.Equal(
            [
                "The parameter 'Name''s label must be 500 characters or fewer.",
                "The parameter 'Name''s default must be 500 characters or fewer.",
            ],
            result.Errors);
    }

    [Fact]
    public async Task Permissions_MustBeRapsPermissions()
    {
        string tooLong = "SVMSecure." + new string('x', 100);

        ReportValidation result = await Validate(Roster() with { Permissions = ["SVMSecure.Personnel", "SVMSecure.Typo", tooLong, " "] });

        Assert.Equal(
            [
                $"The permission '{tooLong[..50]}…' is longer than 100 characters.",
                "RAPS has no permission named 'SVMSecure.Typo'.",
                $"RAPS has no permission named '{tooLong[..50]}…'.",
            ],
            result.Errors);
        Assert.Equal(["SVMSecure.Personnel"], result.Permissions);
    }
}
