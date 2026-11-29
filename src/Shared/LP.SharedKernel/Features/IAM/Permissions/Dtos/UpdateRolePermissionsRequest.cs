namespace LP.SharedKernel.Features.IAM.Permissions.Dtos;

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<string> PermissionKeys);
