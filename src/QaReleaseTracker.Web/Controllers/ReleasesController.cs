using Microsoft.AspNetCore.Mvc;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;

namespace QaReleaseTracker.Web.Controllers;

[ApiController]
[Route("api/releases")]
public class ReleasesController : ControllerBase
{
    private readonly ReleaseService _releases;
    private readonly ReleaseEvaluationService _evaluation;
    private readonly ReadinessService _readiness;

    public ReleasesController(
        ReleaseService releases,
        ReleaseEvaluationService evaluation,
        ReadinessService readiness)
    {
        _releases = releases;
        _evaluation = evaluation;
        _readiness = readiness;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ReleaseListItemDto>>> List(CancellationToken cancellationToken) =>
        Ok(await _releases.ListAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReleaseDetailsDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _releases.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ReleaseDto>> Create(CreateReleaseRequest request, CancellationToken cancellationToken)
    {
        var created = await _releases.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ReleaseDto>> Update(int id, UpdateReleaseRequest request, CancellationToken cancellationToken) =>
        Ok(await _releases.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/evaluate")]
    public async Task<ActionResult<EvaluateReleaseResultDto>> Evaluate(int id, CancellationToken cancellationToken) =>
        Ok(await _evaluation.EvaluateAsync(id, cancellationToken));

    [HttpPost("{id:int}/approve")]
    public async Task<ActionResult<ReleaseDto>> Approve(int id, CancellationToken cancellationToken) =>
        Ok(await _releases.ApproveAsync(id, cancellationToken));

    [HttpGet("{id:int}/readiness")]
    public async Task<IActionResult> Readiness(int id, [FromQuery] string format = "json", CancellationToken cancellationToken = default)
    {
        if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var csv = await _readiness.ExportCsvAsync(id, cancellationToken);
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", $"release-{id}-readiness.csv");
        }

        return Ok(await _readiness.GetAsync(id, cancellationToken));
    }
}
