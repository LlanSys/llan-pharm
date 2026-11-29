using System.Text.Json;

namespace LP.SharedKernel.Features.IAM.Users.Dtos;

public sealed record RegisterPasskeyRequest(JsonElement AttestationResponse);
