using LP.Application.Contracts.Interfaces.Common;
using LP.SharedKernel.Dtos.Common;
using LP.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using MediatR;
using System;

namespace LP.Application.Features.ControlPlane.Tenants.Commands;

public record ApproveTenantCommand(Guid TenantId, string? EvidenceReference, bool Retry = false) : IRequest<AppResponse<TenantResponse>>, INoCacheInvalidation;
