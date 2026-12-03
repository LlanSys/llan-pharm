using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LP.Api.Features.Operations.ClinicalIntake.Dtos;

public sealed class PrescriptionEvidenceUploadForm
{
    public Guid OperationId { get; set; }
    [Required] public IFormFile File { get; set; } = null!;
}
