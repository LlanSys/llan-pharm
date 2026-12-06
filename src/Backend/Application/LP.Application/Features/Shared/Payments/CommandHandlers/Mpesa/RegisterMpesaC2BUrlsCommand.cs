using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using MediatR;

namespace LP.Application.Features.Shared.Payments.CommandHandlers.Mpesa;

public sealed record RegisterMpesaC2BUrlsCommand() : IRequest<AppResponse<string>>, INoCacheInvalidation;
