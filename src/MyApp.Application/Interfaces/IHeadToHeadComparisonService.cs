using MyApp.Application.Dtos;

namespace MyApp.Application.Interfaces;

public interface IHeadToHeadComparisonService
{
    Task<OperationResult<AthleteComparisonOverviewDto>> GetComparisonOverviewAsync(
        int userId,
        int? opponentUserId = null,
        CancellationToken ct = default);

    Task<OperationResult<GymHeadToHeadResultDto>> CompareGymsHeadToHeadAsync(
        int firstGymId,
        int secondGymId,
        CancellationToken ct = default);
}
