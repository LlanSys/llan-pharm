using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.IAM.Users.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.IAM.DataContext;

namespace LP.Persistence.Features.IAM.Users.Repositories;

internal sealed class IamUserRepository(IamDBContext context) : Repository<AppUser>(context), IUserRepository { }
