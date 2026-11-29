using LP.Domain.Features.IAM.Users.Contracts.Repositories;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Shared.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Shared.DataContext;

namespace LP.Persistence.Features.Shared.FailedMessages.Repositories;

internal sealed class SharedFailedMessageRepository(SharedDBContext context) : Repository<FailedMessage>(context), IFailedMessageRepository { }
