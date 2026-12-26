using Asp.Versioning;
using FootballManager.Api.Extensions;
using FootballManager.Api.Responses.Vision;
using FootballManager.Application.Services;
using FootballManager.Domain.Vision;
using Mapster;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FootballManager.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/club-vision")]
public sealed class ClubVisionController(IClubVisionService service) : ControllerBase
{
    [HttpGet]
    public async Task<Results<Ok<ClubVisionResponse>, BadRequest, NotFound, ProblemHttpResult>> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var result = await service.GetClubVisionAsync(cancellationToken);
        return result.ToGetResult<ClubVision, ClubVisionResponse>(vision => vision.Adapt<ClubVisionResponse>());
    }
}
