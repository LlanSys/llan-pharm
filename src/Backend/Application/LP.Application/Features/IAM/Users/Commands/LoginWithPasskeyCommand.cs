using LP.Application.Contracts.Interfaces.Common;
using System.Text.Json;
using LP.SharedKernel.Features.IAM.Users.Dtos;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public sealed record LoginWithPasskeyCommand(string? Username, Guid CorrelationId, JsonElement AssertionResponse) : IRequest<AppResponse<LoginResponse>>, INoCacheInvalidation;
