using System.ComponentModel.DataAnnotations;
using Complaint.API.Models;

namespace Complaint.API.Configuration;

public sealed class ComplaintSlaOptions
{
    public const string SectionName = "ComplaintSla";

    [Range(1, 8760)]
    public int CriticalHours { get; init; } = 4;

    [Range(1, 8760)]
    public int HighHours { get; init; } = 24;

    [Range(1, 8760)]
    public int MediumHours { get; init; } = 72;

    [Range(1, 8760)]
    public int LowHours { get; init; } = 120;

    [Range(1, 168)]
    public int ApproachingDeadlineHours { get; init; } = 24;

    public int GetHours(ComplaintPriority priority) => priority switch
    {
        ComplaintPriority.Critical => CriticalHours,
        ComplaintPriority.High => HighHours,
        ComplaintPriority.Medium => MediumHours,
        ComplaintPriority.Low => LowHours,
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unsupported complaint priority.")
    };
}
