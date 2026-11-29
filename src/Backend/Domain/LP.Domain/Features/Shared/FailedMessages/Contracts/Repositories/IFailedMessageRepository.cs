using LP.Domain.Features.Shared.FailedMessages.Entities;
using LP.Domain.Shared.Contracts.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace LP.Domain.Features.Shared.FailedMessages.Contracts.Repositories;

public interface IFailedMessageRepository : IRepository<FailedMessage>
{
}
