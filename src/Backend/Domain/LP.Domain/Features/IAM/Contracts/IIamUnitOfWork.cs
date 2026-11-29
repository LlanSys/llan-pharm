using LP.Domain.Features.IAM.PlatformStaff.Entities;
using LP.Domain.Shared.Contracts;
using LP.Domain.Features.IAM.Menus.Contracts.Repositories;
using LP.Domain.Features.IAM.Permissions.Contracts.Repositories;
using LP.Domain.Features.IAM.ReferenceData.Entities;
using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.IAM.Menus.Entities;
using LP.Domain.Features.IAM.Users.Entities;

namespace LP.Domain.Features.IAM.Contracts;

public interface IIamUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<PlatformStaffChange> PlatformStaffChanges { get; }
    IRepository<AppRole> RoleRepository { get; }
    IRepository<NavigationOverride> NavigationOverrides { get; }
    IUserRepository UserRepository { get; }
    ISessionRepository SessionRepository { get; }
    ITokenRepository TokenRepository { get; }
    IAppUserProfileRepository AppUserProfileRepository { get; }
    IAppUserTotpSecretRepository AppUserTotpSecretRepository { get; }
    ITempTotpSecretRepository TempTotpSecretRepository { get; }
    IPermissionRepository PermissionRepository { get; }
    IMenuRepository MenuRepository { get; }
    IRepository<PermissionContext> PermissionContextRepository { get; }
    IRepository<PermissionResource> PermissionResourceRepository { get; }
    IRepository<PermissionAction> PermissionActionRepository { get; }
    IRepository<MenuPlacement> MenuPlacementRepository { get; }
    IRepository<MenuIcon> MenuIconRepository { get; }
    IRepository<MenuRoute> MenuRouteRepository { get; }
    IPasskeyChallengeRepository PasskeyChallengeRepository { get; }
    IRepository<Fido2Credential> Fido2CredentialRepository { get; }
}
