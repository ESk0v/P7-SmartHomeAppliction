using Microsoft.EntityFrameworkCore;
using SmartHomeApplicationAPI.Hangfire.Models;
using SmartHomeApplicationAPI.Hangfire.Repository;
using SmartHomeApplicationAPI.Service;
using Utilities.Models;

namespace SmartHomeApplicationAPI.Hangfire.Services;

public class PlanReevaluationService : IPlanReevaluationService
{
    private readonly IPlanReevaluationRepository _repo;
    private readonly IPlanService _service;
    private readonly ICreatePlanService _optimizer;

    public PlanReevaluationService(IPlanReevaluationRepository repo, IPlanService service, ICreatePlanService optimizer)
    {
        _repo = repo;
        _service = service;
        _optimizer = optimizer;
    }

    public async Task ReevaluateTomorrowPlansAsync()
    {
        TimeZoneInfo copenhagen = TimeZoneInfo.FindSystemTimeZoneById("Europe/Copenhagen");
        DateTime tomorrowCopenhagen = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, copenhagen).Date.AddDays(1);

        DateTime targetDayStartUtc = TimeZoneInfo.ConvertTimeToUtc(tomorrowCopenhagen, copenhagen);
        DateTime targetDayEndUtc = TimeZoneInfo.ConvertTimeToUtc(tomorrowCopenhagen.AddDays(1), copenhagen);
        
        List<PlanReevaluationCandidate> candidates = await _repo.GetCandidateAsync(DateTime.UtcNow, targetDayStartUtc, targetDayEndUtc);

        DateTime ToUtc(DateTime value) => value.Kind == DateTimeKind.Utc 
            ? value : value.Kind == DateTimeKind.Unspecified
            ? TimeZoneInfo.ConvertTimeToUtc(value, copenhagen)
            : value.ToUniversalTime();

        foreach (PlanReevaluationCandidate candidate in candidates)
        {
            DateTime windowStartUtc = ToUtc(candidate.WindowStart);
            DateTime windowEndUtc = ToUtc(candidate.WindowEnd);

            List<OptimizationResultDTO> intervals = await _optimizer.OptimizeAsync(new OptimizationRequestDTO
            {
               Area = candidate.AreaCode,
               UserDeviceId = candidate.UserDeviceId,
               DevicePresetId = candidate.OptimizePresetId,
               StartWindow = windowStartUtc,
               EndWindow = windowEndUtc,
               ChargeStopPercentage = candidate.ChargeStopPercentage,
               Priority = candidate.OptimizationObjective 
            });

            PlanDTO? saved = await _service.SaveGeneratedPlanAsync(candidate.UserId, new SaveGeneratedPlanRequestDto
            {
                ReplacesPlanId = candidate.PlanId,
                UserDeviceId = candidate.UserDeviceId,
                PlanName = candidate.PlanName,
                AreaCode = candidate.AreaCode,
                WindowStart = windowStartUtc,
                WindowEnd = windowEndUtc,
                OptimizationObjective = candidate.OptimizationObjective,
                PresetId = candidate.SavedPresetId,
                ChargeStopPercentage = candidate.ChargeStopPercentage,
                Intervals = intervals
            });

            if (saved is null)
            {
                throw new InvalidOperationException($"Could not replace plan {candidate.PlanId}.");
            }
        }
    }
}