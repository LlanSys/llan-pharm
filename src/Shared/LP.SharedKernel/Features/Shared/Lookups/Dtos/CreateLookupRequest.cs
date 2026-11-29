using System.ComponentModel.DataAnnotations;

namespace LP.SharedKernel.Features.Shared.Lookups.Dtos;

public sealed record CreateLookupRequest(
    [Required, StringLength(100)] string Code,
    [Required, StringLength(200)] string Description);
