using QaReleaseTracker.Application.Abstractions;
using QaReleaseTracker.Application.Common;
using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;
using QaReleaseTracker.Domain.Exceptions;

namespace QaReleaseTracker.Application.Services;

public class ProjectService
{
    private readonly IQaRepository _repository;

    public ProjectService(IQaRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var projects = await _repository.GetProjectsAsync(cancellationToken);
        return projects
            .Select(p => new ProjectDto(p.Id, p.Name, p.Code, p.CreatedAt))
            .ToList();
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ValidationException("Project name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Code))
        {
            throw new ValidationException("Project code is required.");
        }

        if (request.Name.Trim().Length > 200)
        {
            throw new ValidationException("Project name cannot exceed 200 characters.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (code.Length > 50)
        {
            throw new ValidationException("Project code cannot exceed 50 characters.");
        }

        var existing = await _repository.GetProjectByCodeAsync(code, cancellationToken);
        if (existing is not null)
        {
            throw new DomainException($"A project with code {code} already exists.");
        }

        var project = new Project
        {
            Name = request.Name.Trim(),
            Code = code,
            CreatedAt = DateTime.UtcNow
        };

        _repository.AddProject(project);
        await _repository.SaveChangesAsync(cancellationToken);

        return new ProjectDto(project.Id, project.Name, project.Code, project.CreatedAt);
    }

    public async Task<ProjectDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var project = await _repository.GetProjectByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Project {id} was not found.");

        return new ProjectDto(project.Id, project.Name, project.Code, project.CreatedAt);
    }
}
