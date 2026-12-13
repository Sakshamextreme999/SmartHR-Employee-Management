namespace SmartHR.API.DTOs;

/// <summary>
/// Role-scoped dashboard summary. HR responses contain statistics for the
/// signed-in HR account's own employees only; SuperAdmin-only sections are
/// null for HR. No salary figures are ever included.
/// </summary>
public class DashboardSummaryDto
{
    public string Scope { get; set; } = string.Empty;

    public int TotalEmployees { get; set; }

    public int ActiveEmployees { get; set; }

    public int InactiveEmployees { get; set; }

    public int TotalDepartments { get; set; }

    public List<DepartmentStatDto> Departments { get; set; } = new();

    public HrAccountStatsDto? HrAccounts { get; set; }

    public List<HrDistributionDto>? HrDistribution { get; set; }

    public OnboardingOverviewDto Onboarding { get; set; } = new();
}

public class DepartmentStatDto
{
    public string Name { get; set; } = string.Empty;

    public int Count { get; set; }

    public int Percent { get; set; }
}

public class HrAccountStatsDto
{
    public int Total { get; set; }

    public int Active { get; set; }

    public int Inactive { get; set; }
}

public class HrDistributionDto
{
    public int? HrAdminId { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Total { get; set; }

    public int Active { get; set; }
}

public class OnboardingOverviewDto
{
    public int NotStarted { get; set; }

    public int InProgress { get; set; }

    public int Completed { get; set; }

    public int MandatoryTasks { get; set; }

    public int VerifiedMandatoryTasks { get; set; }
}
