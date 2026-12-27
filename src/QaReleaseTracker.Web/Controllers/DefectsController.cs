using Microsoft.AspNetCore.Mvc;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Application.Services;

namespace QaReleaseTracker.Web.Controllers;

[ApiController]
[Route("api/defects")]
public class DefectsController : ControllerBase
{
    private readonly DefectService _defects;

    public DefectsController(DefectService defects)
    {
        _defects = defects;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DefectDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _defects.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<DefectDto>> Create(CreateDefectRequest request, CancellationToken cancellationToken)
    {
        var created = await _defects.CreateAsync(request, cancellationToken);
        return Created($"/api/releases/{created.ReleaseId}", created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DefectDto>> Update(int id, UpdateDefectRequest request, CancellationToken cancellationToken) =>
        Ok(await _defects.UpdateAsync(id, request, cancellationToken));
}
