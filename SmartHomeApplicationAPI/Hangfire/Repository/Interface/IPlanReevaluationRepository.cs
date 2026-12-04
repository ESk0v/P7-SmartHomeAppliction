using SmartHomeApplicationAPI.Hangfire.Models;

namespace SmartHomeApplicationAPI.Hangfire.Repository;

public interface IPlanReevaluationRepository
{
    Task<List<PlanReevaluationCandidate>> GetCandidateAsync(
        DateTime nowLocal,
        DateTime targetDayStart,
        DateTime targetDayEnd
    );
}

