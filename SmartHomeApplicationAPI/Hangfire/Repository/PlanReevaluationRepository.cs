using Microsoft.EntityFrameworkCore;
using SmartHomeApplicationAPI.Hangfire.Models;
using SmartHomeApplicationAPI.Infrastructure;

namespace SmartHomeApplicationAPI.Hangfire.Repository;

public class PlanReevaluationRepository : IPlanReevaluationRepository
{
    private readonly SmartHomeDbContext _db;

    public PlanReevaluationRepository(SmartHomeDbContext db)
    {
        _db = db;
    }

    public Task<List<PlanReevaluationCandidate>> GetCandidateAsync(DateTime nowLocal, DateTime targetDayStart, DateTime targetDayEnd)
    {
        return _db.Plan
            .AsNoTracking()
            .Where(plan =>
                plan.UserDevice.Device!.Category == "Interruptible" &&
                plan.PlanEndTime > nowLocal &&
                plan.WindowStartTime < targetDayEnd &&
                plan.WindowEndTime > targetDayStart &&
                !_db.Plan.Any(previous =>
                    previous.NextPlanId == plan.Id &&
                    previous.PlanEndTime > nowLocal) &&
                (plan.UserDevice.User!.PriceArea == "DK1" ||
                 plan.UserDevice.User.PriceArea == "DK2"))
            .Select(plan => new
            {
                plan.UserDevice.UserId,
                AreaCode = plan.UserDevice.User!.PriceArea,
                plan.Id,
                plan.UserDeviceId,
                plan.Name,
                SavedPresetId = plan.DevicePresetId,
                OptimizePresetId = plan.DevicePresetId ??
                    _db.Preset
                        .Where(preset => preset.DeviceId == plan.UserDevice.DeviceId)
                        .OrderBy(preset => preset.Id)
                        .Select(preset => (int?)preset.Id)
                        .FirstOrDefault(),
                plan.ChargeStopPercentage,
                plan.WindowStartTime,
                plan.WindowEndTime,
                plan.OptimizationObjective
            })
            .Where(candidate => candidate.OptimizePresetId.HasValue)
            .Select(candidate => new PlanReevaluationCandidate(
                candidate.UserId,
                candidate.AreaCode,
                candidate.Id,
                candidate.UserDeviceId,
                candidate.Name,
                candidate.SavedPresetId,
                candidate.OptimizePresetId!.Value,
                candidate.ChargeStopPercentage,
                candidate.WindowStartTime,
                candidate.WindowEndTime,
                candidate.OptimizationObjective
                ))
            .ToListAsync();
    }
}