using System;

namespace LP.Api.Features.ControlPlane.Tenants.Dtos;

public record MigrateTenantStampRequest(
    Guid NewDeploymentStampId,
    string NewDatabaseConnectionString,
    string? NewClientOrigin = null);
