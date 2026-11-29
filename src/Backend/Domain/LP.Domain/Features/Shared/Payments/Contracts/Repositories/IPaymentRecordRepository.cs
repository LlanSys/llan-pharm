using LP.Domain.Shared.Contracts.Repositories;
using LP.Domain.Features.Shared.Payments.Entities;

namespace LP.Domain.Features.Shared.Payments.Contracts.Repositories;

public interface IPaymentRecordRepository : IRepository<PaymentRecord>;
