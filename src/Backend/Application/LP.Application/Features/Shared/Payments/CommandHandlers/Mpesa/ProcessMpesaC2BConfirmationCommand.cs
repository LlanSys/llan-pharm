using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;
using System.Text.Json;

namespace LP.Application.Features.Shared.Payments.CommandHandlers.Mpesa;

public sealed record ProcessMpesaC2BConfirmationCommand(JsonElement Payload) : IRequest<AppResponse<string>>, INoCacheInvalidation;
