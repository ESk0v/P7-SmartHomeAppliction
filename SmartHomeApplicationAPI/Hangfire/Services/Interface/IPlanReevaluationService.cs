using Hangfire;

namespace SmartHomeApplicationAPI.Hangfire.Services;

public interface IPlanReevaluationService
{
    [AutomaticRetry(Attempts =3)]
    Task ReevaluateTomorrowPlansAsync();
}