using QaReleaseTracker.Application.Dtos;
using QaReleaseTracker.Domain.Entities;

namespace QaReleaseTracker.Application.Services;

internal static class DefectMapper
{
    public static DefectDto ToDto(Defect defect) =>
        new(
            defect.Id,
            defect.ReleaseId,
            defect.Title,
            defect.Severity,
            defect.Status,
            defect.IsBlocker,
            defect.ExternalKey,
            defect.Description,
            defect.StepsToReproduce,
            defect.ExpectedResult,
            defect.ActualResult,
            defect.Attachments
                .OrderBy(a => a.Id)
                .Select(a => new DefectAttachmentDto(a.Id, a.FileName, a.ContentType, a.Kind, a.SizeBytes))
                .ToList());
}
