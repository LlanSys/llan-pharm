using LP.Application.Contracts.Interfaces.Common;
using System.Text.Json;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.IAM.Users.Commands;

public record RequestPasskeyRegistrationOptionsCommand : IRequest<AppResponse<JsonElement>>, INoCacheInvalidation;
