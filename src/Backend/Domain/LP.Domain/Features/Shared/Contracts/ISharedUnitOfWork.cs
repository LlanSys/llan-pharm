using LP.Domain.Shared.Contracts.Common;
using LP.Domain.Shared.Contracts;
using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.Shared.EmailTemplates.Contracts.Repositories;
using LP.Domain.Features.Shared.FailedMessages.Contracts.Repositories;

using LP.Domain.Features.Shared.Payments.Contracts.Repositories;
using LP.Domain.Features.Shared.OrgSettings.Contracts.Repositories;

namespace LP.Domain.Features.Shared.Contracts;

public interface ISharedUnitOfWork : ITransactionalUnitOfWork
{

    IEmailTemplateRepository EmailTemplateRepository { get; }
    IFailedMessageRepository FailedMessageRepository { get; }
    IPaymentRecordRepository PaymentRecordRepository { get; }
    IOrgSettingRepository OrgSettingRepository { get; }

    Task<int> CompleteWithEventsAsync(List<IIntegrationEvent>? appEvents = null, CancellationToken ct = default);
}
