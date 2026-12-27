using Microsoft.AspNetCore.Mvc;
using QaReleaseTracker.Application.Abstractions;

namespace QaReleaseTracker.Web.Controllers;

[ApiController]
[Route("api/metrics")]
public class MetricsController : ControllerBase
{
    private readonly IQaRepository _repository;

    public MetricsController(IQaRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await _repository.GetAllMetricsAsync(cancellationToken));
}
