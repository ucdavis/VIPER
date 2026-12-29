using Viper.Areas.ReportBuilder.Services;

namespace Viper.test.ReportBuilder;

/// <summary>
/// SQL Server's catalog views don't record a T-SQL procedure's parameter defaults
/// (sys.parameters.has_default_value is CLR-only and always false here), so this reads them back
/// out of the procedure's own CREATE text instead.
/// </summary>
public sealed class ReportProcedureDefaultsTests
{
    [Fact]
    public void NoDefinition_HasNoDefaults()
    {
        Assert.Empty(ReportProcedureDefaults.ParameterNamesWithDefaults(null));
        Assert.Empty(ReportProcedureDefaults.ParameterNamesWithDefaults("   "));
    }

    [Fact]
    public void NotAProcedureDefinition_HasNoDefaults()
    {
        Assert.Empty(ReportProcedureDefaults.ParameterNamesWithDefaults("SELECT 1"));
    }

    [Fact]
    public void ParametersWithAndWithoutDefaults_AreTold_Apart()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults("""
            CREATE PROCEDURE [report].[usp_Leave]
                @LoginId nvarchar(50),
                @Year int = NULL,
                @Region nvarchar(20) = NULL
            AS
            BEGIN
                SELECT 1
            END
            """);

        Assert.Equal(["@Region", "@Year"], result.OrderBy(n => n, StringComparer.Ordinal));
    }

    [Fact]
    public void OutputParameterWithNoDefault_HasNoDefault()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo @Count int OUTPUT AS BEGIN SELECT 1 END");

        Assert.Empty(result);
    }

    [Fact]
    public void ACommaInsideAParametersOwnTypeParens_DoesNotSplitIt()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo @Amount decimal(18, 2) = 0 AS BEGIN SELECT 1 END");

        Assert.Equal(["@Amount"], result);
    }

    [Fact]
    public void ACommaOrParenInsideAStringDefault_DoesNotConfuseParsing()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo @Label varchar(50) = 'a, (b)', @Next int AS BEGIN SELECT 1 END");

        Assert.Equal(["@Label"], result);
    }

    [Fact]
    public void TheOptionalAsBeforeAParametersType_DoesNotEndTheParameterList()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults("""
            CREATE PROCEDURE dbo.Foo
                @Mode AS varchar(10) = 'x',
                @Count AS int
            AS
            BEGIN
                SELECT 1
            END
            """);

        Assert.Equal(["@Mode"], result);
    }

    [Fact]
    public void ExecuteAsClauseAfterTheParameterList_DoesNotHideAnEarlierDefault()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo @A int = 1 WITH EXECUTE AS CALLER AS BEGIN SELECT 1 END");

        Assert.Equal(["@A"], result);
    }

    [Fact]
    public void CommentsInTheParameterList_AreIgnored()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults("""
            CREATE PROCEDURE dbo.Foo
                -- a comment, with a comma
                @A int = 1,
                /* @Ignored int = 1, */
                @B int
            AS
            BEGIN
                SELECT 1
            END
            """);

        Assert.Equal(["@A"], result);
    }

    [Fact]
    public void CreateOrAlter_IsRecognizedTheSameAsCreate()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE OR ALTER PROCEDURE dbo.Foo @A int = 1, @B int AS BEGIN SELECT 1 END");

        Assert.Equal(["@A"], result);
    }

    [Fact]
    public void ANonAsciiLetterInAParameterName_IsPartOfTheName()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo @Année int = 1 AS BEGIN SELECT 1 END");

        Assert.Equal(["@Année"], result);
    }

    [Fact]
    public void AnAtSignInTheProcedureNameItself_IsNotMistakenForAParameter()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE [report].[mail@archive] @Region int = NULL AS SELECT 1 AS Name");

        Assert.Equal(["@Region"], result);
    }

    [Fact]
    public void ANestedBlockComment_IsIgnoredInFull()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE [report].[Foo] /* outer /* inner */ AS ignored */ @Region int = NULL AS SELECT 1 AS Name");

        Assert.Equal(["@Region"], result);
    }

    [Fact]
    public void ADoubleQuotedIdentifierNamedAs_DoesNotEndTheParameterList()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE [report].\"AS\" @Region int = NULL AS SELECT 1 AS Name");

        Assert.Equal(["@Region"], result);
    }

    [Fact]
    public void ACommentMarkerInsideADoubleQuotedIdentifier_IsNotTreatedAsAComment()
    {
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE [report].\"AS--x\" @Region int = NULL AS SELECT 1");

        Assert.Equal(["@Region"], result);
    }

    [Fact]
    public void TheWholeParameterListWrappedInParens_IsStillRead()
    {
        // Valid but unusual T-SQL: the outer parens put every top-level ',' and '=' one level
        // deep, so without unwrapping them first, no default would ever be found.
        IReadOnlySet<string> result = ReportProcedureDefaults.ParameterNamesWithDefaults(
            "CREATE PROCEDURE dbo.Foo (@Dept varchar(20) = NULL, @Count int) AS BEGIN SELECT 1 END");

        Assert.Equal(["@Dept"], result);
    }
}
