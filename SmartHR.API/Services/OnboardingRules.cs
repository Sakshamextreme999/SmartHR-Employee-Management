using SmartHR.API.Models;

namespace SmartHR.API.Services;

/// <summary>
/// Central onboarding business rules so every controller derives status and
/// completion from exactly the same definitions.
/// </summary>
public static class OnboardingRules
{
    public const string StatusNotStarted = "NotStarted";
    public const string StatusInProgress = "InProgress";
    public const string StatusCompleted = "Completed";

    public const string StatusActive = "Active";
    public const string StatusInactive = "Inactive";

    /// <summary>
    /// The standard checklist generated for every newly created employee.
    /// Mandatory items must all be verified before the employee may be
    /// marked Active.
    /// </summary>
    public static readonly IReadOnlyList<OnboardingTaskTemplate>
        StandardChecklist = new OnboardingTaskTemplate[]
        {
            new("Submit identity documents", "Documents", true),
            new("Signed employment contract", "Documents", true),
            new("Laptop and system access", "IT Setup", true),
            new("Email and tool accounts", "IT Setup", true),
            new("Security awareness training", "Training", true),
            new("Payroll and tax forms", "Payroll", true),
            new("Benefits enrollment", "Payroll", false),
            new("Meet the team and culture orientation", "Training", false)
        };

    /// <summary>
    /// Derives the employee onboarding status from the checklist.
    /// No tasks -> NotStarted; every mandatory task verified -> Completed;
    /// otherwise InProgress. When no mandatory task exists, completion
    /// falls back to "all tasks verified".
    /// </summary>
    public static string ComputeStatus(IEnumerable<OnboardingTask> tasks)
    {
        var list = tasks.ToList();

        if (list.Count == 0)
            return StatusNotStarted;

        var mandatory = list.Where(t => t.IsMandatory).ToList();

        if (mandatory.Count > 0)
        {
            return mandatory.All(t => t.IsVerified)
                ? StatusCompleted
                : StatusInProgress;
        }

        return list.All(t => t.IsVerified)
            ? StatusCompleted
            : StatusInProgress;
    }

    /// <summary>
    /// An employee may only be marked Active when every mandatory task on
    /// the checklist is verified. An empty mandatory set is vacuously
    /// compliant.
    /// </summary>
    public static bool CanBeActive(IEnumerable<OnboardingTask> tasks)
    {
        var mandatory = tasks.Where(t => t.IsMandatory).ToList();

        return mandatory.All(t => t.IsVerified);
    }
}

public record OnboardingTaskTemplate(
    string Title,
    string Category,
    bool IsMandatory);
