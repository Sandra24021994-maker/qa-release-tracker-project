namespace QaReleaseTracker.Application.Dtos;

public sealed record ProjectDto(int Id, string Name, string Code, DateTime CreatedAt);

public sealed record CreateProjectRequest(string Name, string Code);
