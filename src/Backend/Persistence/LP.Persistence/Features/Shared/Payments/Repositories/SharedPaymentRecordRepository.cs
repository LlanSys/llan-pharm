using LP.Domain.Features.Shared.Payments.Contracts.Repositories;
using LP.Domain.Features.Shared.Payments.Entities;
using LP.Persistence.Common.Repositories;
using LP.Persistence.Features.Shared.DataContext;

namespace LP.Persistence.Features.Shared.Payments.Repositories;

internal sealed class SharedPaymentRecordRepository(SharedDBContext context) : Repository<PaymentRecord>(context), IPaymentRecordRepository;
