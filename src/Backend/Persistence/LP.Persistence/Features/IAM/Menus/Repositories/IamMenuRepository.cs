using LP.Domain.Features.IAM.Menus.Contracts.Repositories;
using LP.Domain.Features.IAM.Menus.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.IAM.DataContext;

namespace LP.Persistence.Features.IAM.Menus.Repositories;

public sealed class IamMenuRepository(IamDBContext context)
    : Repository<MenuItem>(context), IMenuRepository;
