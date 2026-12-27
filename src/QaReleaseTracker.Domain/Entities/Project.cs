namespace QaReleaseTracker.Domain.Entities;

public class Project
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public ICollection<Release> Releases { get; set; } = new List<Release>();
}
