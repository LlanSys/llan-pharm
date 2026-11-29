using System.ComponentModel.DataAnnotations;

namespace LP.SharedKernel.Features.IAM.Users.Dtos;

public sealed record CreateRoleRequest([Required, StringLength(80)] string Name);
