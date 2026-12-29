namespace Viper.Models.Logins;

/// <summary>
/// Entity for Logins.dbo.AppsApprovers: people with approver or reviewer access to an application,
/// by department. Maintained on VIPER 1's Manage Access pages.
/// </summary>
public class AppsApprover
{
    public int RecordId { get; set; }
    public int AppId { get; set; }
    public string? MothraId { get; set; }
    public string? DeptCode { get; set; }
}
