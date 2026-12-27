using Microsoft.AspNetCore.Mvc;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;

namespace QaReleaseTracker.Web.Controllers;

[ApiController]
[Route("api/test-runs")]
public class TestRunsController : ControllerBase
{
    private readonly TestRunService _testRuns;

    public TestRunsController(TestRunService testRuns)
    {
        _testRuns = testRuns;
    }

    [HttpPost]
    public async Task<ActionResult<TestRunDto>> Create(CreateTestRunRequest request, CancellationToken cancellationToken)
    {
        var created = await _testRuns.IngestAsync(request, cancellationToken);
        return Created($"/api/releases/{created.ReleaseId}", created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TestRunDto>> Update(int id, UpdateTestRunRequest request, CancellationToken cancellationToken) =>
        Ok(await _testRuns.UpdateAsync(id, request, cancellationToken));
}
