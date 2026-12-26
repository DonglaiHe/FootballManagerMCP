using FluentResults;
using FootballManager.Application.Exceptions;
using FootballManager.Application.Interfaces;
using FootballManager.Application.ResultErrors;
using FootballManager.Domain.Vision;

namespace FootballManager.Application.Services;

public interface IClubVisionService
{
    Task<Result<ClubVision>> GetClubVisionAsync(CancellationToken cancellationToken = default);
}

public sealed class ClubVisionService(IClubVisionGameClient game) : IClubVisionService
{
    public async Task<Result<ClubVision>> GetClubVisionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return Result.Ok(await game.GetClubVisionAsync(cancellationToken));
        }
        catch (GameUnavailableException exception)
        {
            return Result.Fail<ClubVision>(new GameUnavailableError(exception.Message));
        }
    }
}
