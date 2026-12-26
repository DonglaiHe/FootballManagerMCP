using FootballManager.Domain.Vision;

namespace FootballManager.Application.Interfaces;

public interface IClubVisionGameClient
{
    Task<ClubVision> GetClubVisionAsync(CancellationToken cancellationToken = default);
}
