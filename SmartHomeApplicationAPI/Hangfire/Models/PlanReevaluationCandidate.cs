namespace SmartHomeApplicationAPI.Hangfire.Models;

public record PlanReevaluationCandidate(
    string UserId,
    string AreaCode,
    int PlanId,
    int UserDeviceId,
    string PlanName,
    int? SavedPresetId,
    int OptimizePresetId,
    int? ChargeStopPercentage,
    DateTime WindowStart,
    DateTime WindowEnd,
    string OptimizationObjective
);

